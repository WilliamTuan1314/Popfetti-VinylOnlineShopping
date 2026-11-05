// Author: Leyang Sun (Identity & Security Specialist) | Authentication Service (PBKDF2 Hashing, Brute-Force Lockout, Session Claims)` |
using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using Popfetti.Models;
using Popfetti.Models.ViewModels;
using Popfetti.Services.Interfaces;
using Popfetti.Utility;

namespace Popfetti.Services.Implementations
{
    public class AuthService : IAuthService
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly SignInManager<ApplicationUser> _signInManager;
        private readonly RoleManager<IdentityRole> _roleManager;
        private readonly IMemoryCache _memoryCache;
        private readonly IEmailSender _emailSender;
        private readonly ILogger<AuthService> _logger;

        public AuthService(
            UserManager<ApplicationUser> userManager,
            SignInManager<ApplicationUser> signInManager,
            RoleManager<IdentityRole> roleManager,
            IMemoryCache memoryCache,
            IEmailSender emailSender,
            ILogger<AuthService> logger)
        {
            _userManager = userManager;
            _signInManager = signInManager;
            _roleManager = roleManager;
            _memoryCache = memoryCache;
            _emailSender = emailSender;
            _logger = logger;
        }

        public bool IsSignedIn(ClaimsPrincipal userPrincipal)
        {
            return _signInManager.IsSignedIn(userPrincipal);
        }

        public async Task<(bool Succeeded, bool IsLockedOut, bool IsSuspended, string? ErrorMessage)> LoginAsync(string email, string password, bool rememberMe)
        {
            if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
            {
                return (false, false, false, "Invalid email address or password.");
            }

            var candidateUser = await _userManager.FindByEmailAsync(email.Trim());
            if (candidateUser != null && (string.Equals(candidateUser.Status, "Suspended", StringComparison.OrdinalIgnoreCase) ||
                                         string.Equals(candidateUser.Status, "Inactive", StringComparison.OrdinalIgnoreCase) ||
                                         string.Equals(candidateUser.Status, "Banned", StringComparison.OrdinalIgnoreCase)))
            {
                _logger.LogWarning("Login rejected for suspended user: {Email}", email);
                return (false, false, true, "Your account has been suspended by the administrator. Please contact customer support.");
            }

            var result = await _signInManager.PasswordSignInAsync(
                email.Trim(),
                password,
                rememberMe,
                lockoutOnFailure: true);

            if (result.Succeeded)
            {
                if (candidateUser != null && (string.Equals(candidateUser.Status, "Suspended", StringComparison.OrdinalIgnoreCase) ||
                                             string.Equals(candidateUser.Status, "Inactive", StringComparison.OrdinalIgnoreCase) ||
                                             string.Equals(candidateUser.Status, "Banned", StringComparison.OrdinalIgnoreCase)))
                {
                    await _signInManager.SignOutAsync();
                    return (false, false, true, "Your account has been suspended by the administrator. Please contact customer support.");
                }

                _logger.LogInformation("User logged in: {Email}", email);
                return (true, false, false, null);
            }

            if (result.IsLockedOut)
            {
                _logger.LogWarning("User account locked out: {Email}", email);
                return (false, true, false, "This account has been temporarily locked due to multiple failed login attempts. Please try again later.");
            }

            return (false, false, false, "Invalid email address or password.");
        }

        public async Task<(bool Succeeded, IEnumerable<string>? Errors)> RegisterAsync(RegisterViewModel model)
        {
            string targetRole = string.Equals(model.Role, "Seller", StringComparison.OrdinalIgnoreCase)
                ? SD.Role_Seller
                : SD.Role_Buyer;

            var user = new ApplicationUser
            {
                UserName = model.Email.Trim(),
                Email = model.Email.Trim(),
                FullName = $"{model.FirstName.Trim()} {model.LastName.Trim()}".Trim(),
                FirstName = model.FirstName.Trim(),
                LastName = model.LastName.Trim(),
                Status = SD.User_Active,
                EmailConfirmed = true,
                CreatedAt = DateTime.UtcNow
            };

            var result = await _userManager.CreateAsync(user, model.Password);
            if (result.Succeeded)
            {
                _logger.LogInformation("New user registered: {Email} with role {Role}", user.Email, targetRole);

                if (!await _roleManager.RoleExistsAsync(targetRole))
                {
                    await _roleManager.CreateAsync(new IdentityRole(targetRole));
                }
                await _userManager.AddToRoleAsync(user, targetRole);

                if (targetRole == SD.Role_Buyer)
                {
                    if (!await _roleManager.RoleExistsAsync(SD.Role_Customer))
                    {
                        await _roleManager.CreateAsync(new IdentityRole(SD.Role_Customer));
                    }
                    await _userManager.AddToRoleAsync(user, SD.Role_Customer);
                }

                await _signInManager.SignInAsync(user, isPersistent: false);
                return (true, null);
            }

            return (false, result.Errors.Select(e => e.Description));
        }

        public async Task<(bool Succeeded, string Message)> SendVerificationCodeAsync(string? email, ClaimsPrincipal? currentUserPrincipal)
        {
            if (string.IsNullOrWhiteSpace(email) || !new System.ComponentModel.DataAnnotations.EmailAddressAttribute().IsValid(email))
            {
                return (false, "Please provide a valid email address.");
            }

            email = email.Trim().ToLowerInvariant();
            string cooldownKey = $"VerifyCode_Cooldown_{email}";

            if (_memoryCache.TryGetValue(cooldownKey, out _))
            {
                return (false, "Please wait before requesting another verification code (60s limit).");
            }

            if (currentUserPrincipal?.Identity?.IsAuthenticated == true)
            {
                var currentUser = await _userManager.GetUserAsync(currentUserPrincipal);
                if (currentUser != null && !string.Equals(currentUser.Email?.Trim(), email, StringComparison.OrdinalIgnoreCase))
                {
                    return (false, "Please provide your own registered account email address.");
                }
            }

            var user = await _userManager.FindByEmailAsync(email);
            if (user == null)
            {
                return (false, "No registered account was found with this email address.");
            }

            string code = Random.Shared.Next(100000, 1000000).ToString("D6");

            _memoryCache.Set($"VerifyCode_{email}", code, TimeSpan.FromMinutes(5));
            _memoryCache.Set(cooldownKey, true, TimeSpan.FromSeconds(60));

            string greetingName = !string.IsNullOrWhiteSpace(user.FirstName)
                ? user.FirstName
                : (!string.IsNullOrWhiteSpace(user.FullName) ? user.FullName : "Collector");

            string subject = "Popfetti Record Shop - Security Verification Code";
            string bodyHtml = $@"
<div style=""font-family:-apple-system,BlinkMacSystemFont,'Segoe UI',Roboto,Helvetica,Arial,sans-serif; max-width:580px; margin:0 auto; padding:32px; border:2px solid #111; background:#ffffff;"">
    <div style=""text-align:center; padding-bottom:20px; border-bottom:2px solid #111;"">
        <h2 style=""margin:0; letter-spacing:2px; font-weight:900; color:#111; text-transform:uppercase;"">POPFETTI RECORD SHOP</h2>
        <p style=""margin:6px 0 0; color:#666; font-size:13px; text-transform:uppercase; letter-spacing:1px;"">Security Verification</p>
    </div>
    <div style=""padding:28px 0;"">
        <p style=""font-size:15px; color:#222; margin-bottom:16px;"">Hello <strong>{greetingName}</strong>,</p>
        <p style=""font-size:14px; color:#444; line-height:1.6;"">We received a security verification request for your Popfetti account (<strong>{email}</strong>). Please enter the following 6-digit verification code to proceed:</p>
        <div style=""text-align:center; margin:30px 0;"">
            <span style=""display:inline-block; font-size:32px; font-weight:900; letter-spacing:8px; color:#d63021; background:#f7f7f7; padding:16px 32px; border:2px dashed #d63021;"">{code}</span>
        </div>
        <p style=""font-size:13px; color:#777; line-height:1.5; text-align:center;"">This verification code is valid for <strong>5 minutes</strong>. If you did not request this, please disregard this email.</p>
    </div>
    <div style=""border-top:1px solid #eee; padding-top:20px; text-align:center; font-size:12px; color:#999;"">
        &copy; {DateTime.UtcNow.Year} Popfetti Record Shop. All rights reserved.
    </div>
</div>";

            try
            {
                await _emailSender.SendEmailAsync(email, subject, bodyHtml);
                _logger.LogInformation("Security verification code {Code} successfully sent to {Email}", code, email);
                return (true, "Verification code has been sent to your email. Valid for 5 minutes.");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to send verification code email to {Email}", email);
                _memoryCache.Remove(cooldownKey);
                return (false, "Failed to send email. Please ensure network/SMTP availability or try again shortly.");
            }
        }

        public async Task<(bool Succeeded, string? ErrorMessage, IEnumerable<string>? Errors)> ForgotPasswordAsync(ForgotPasswordViewModel model)
        {
            string email = model.Email.Trim().ToLowerInvariant();
            string codeKey = $"VerifyCode_{email}";

            if (!_memoryCache.TryGetValue(codeKey, out string? cachedCode) || string.IsNullOrEmpty(cachedCode))
            {
                return (false, "Verification code has expired or was not requested. Please request a new code.", null);
            }

            if (!string.Equals(cachedCode.Trim(), model.Code.Trim(), StringComparison.Ordinal))
            {
                return (false, "Invalid verification code. Please check your email and try again.", null);
            }

            var user = await _userManager.FindByEmailAsync(email);
            if (user == null)
            {
                return (false, "No user account was found with this email address.", null);
            }

            var resetToken = await _userManager.GeneratePasswordResetTokenAsync(user);
            var result = await _userManager.ResetPasswordAsync(user, resetToken, model.NewPassword);

            if (result.Succeeded)
            {
                _memoryCache.Remove(codeKey);
                _memoryCache.Remove($"VerifyCode_Cooldown_{email}");
                _logger.LogInformation("Password successfully reset for user {Email}", email);
                return (true, null, null);
            }

            return (false, null, result.Errors.Select(e => e.Description));
        }

        public async Task SignOutAsync()
        {
            await _signInManager.SignOutAsync();
        }
    }
}
