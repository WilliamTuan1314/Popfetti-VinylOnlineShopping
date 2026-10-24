using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Popfetti.DataAccess.Data;
using Popfetti.Models;
using Popfetti.Models.ViewModels;
using Popfetti.Utility;

namespace Popfetti.web.Controllers
{
    public class AccountController : Controller
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly SignInManager<ApplicationUser> _signInManager;
        private readonly RoleManager<IdentityRole> _roleManager;
        private readonly IMemoryCache _memoryCache;
        private readonly IEmailSender _emailSender;
        private readonly ILogger<AccountController> _logger;
        private readonly ApplicationDbContext _db;
        private readonly IWebHostEnvironment _env;

        private static readonly Regex PasswordRegex = new(
            @"^(?=.*[a-z])(?=.*[A-Z])(?=.*\d)(?=.*[^a-zA-Z\d\s])[^\s]{8,20}$",
            RegexOptions.Compiled);

        public AccountController(
            UserManager<ApplicationUser> userManager,
            SignInManager<ApplicationUser> signInManager,
            RoleManager<IdentityRole> roleManager,
            IMemoryCache memoryCache,
            IEmailSender emailSender,
            ILogger<AccountController> logger,
            ApplicationDbContext db,
            IWebHostEnvironment env)
        {
            _userManager = userManager;
            _signInManager = signInManager;
            _roleManager = roleManager;
            _memoryCache = memoryCache;
            _emailSender = emailSender;
            _logger = logger;
            _db = db;
            _env = env;
        }

        // GET: /Account/Login
        [HttpGet]
        public IActionResult Login(string? returnUrl = null)
        {
            if (_signInManager.IsSignedIn(User))
            {
                return RedirectToAction("Index", "Home");
            }

            ViewData["ReturnUrl"] = returnUrl;
            return View(new LoginViewModel { ReturnUrl = returnUrl });
        }

        // POST: /Account/Login
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(LoginViewModel model, string? returnUrl = null)
        {
            returnUrl ??= Url.Content("~/");
            ViewData["ReturnUrl"] = returnUrl;

            if (ModelState.IsValid)
            {
                var candidateUser = await _userManager.FindByEmailAsync(model.Email.Trim());
                if (candidateUser != null && (string.Equals(candidateUser.Status, "Suspended", StringComparison.OrdinalIgnoreCase) ||
                                             string.Equals(candidateUser.Status, "Inactive", StringComparison.OrdinalIgnoreCase) ||
                                             string.Equals(candidateUser.Status, "Banned", StringComparison.OrdinalIgnoreCase)))
                {
                    _logger.LogWarning("Login rejected for suspended user: {Email}", model.Email);
                    ModelState.AddModelError(string.Empty, "Your account has been suspended by the administrator. Please contact customer support.");
                    return View(model);
                }

                var result = await _signInManager.PasswordSignInAsync(
                    model.Email.Trim(),
                    model.Password,
                    model.RememberMe,
                    lockoutOnFailure: true);

                if (result.Succeeded)
                {
                    if (candidateUser != null && (string.Equals(candidateUser.Status, "Suspended", StringComparison.OrdinalIgnoreCase) ||
                                                 string.Equals(candidateUser.Status, "Inactive", StringComparison.OrdinalIgnoreCase) ||
                                                 string.Equals(candidateUser.Status, "Banned", StringComparison.OrdinalIgnoreCase)))
                    {
                        await _signInManager.SignOutAsync();
                        ModelState.AddModelError(string.Empty, "Your account has been suspended by the administrator. Please contact customer support.");
                        return View(model);
                    }

                    _logger.LogInformation("User logged in: {Email}", model.Email);
                    if (Url.IsLocalUrl(returnUrl))
                    {
                        return LocalRedirect(returnUrl);
                    }
                    return RedirectToAction("Index", "Home");
                }

                if (result.IsLockedOut)
                {
                    _logger.LogWarning("User account locked out: {Email}", model.Email);
                    ModelState.AddModelError(string.Empty, "This account has been temporarily locked due to multiple failed login attempts. Please try again later.");
                    return View(model);
                }

                ModelState.AddModelError(string.Empty, "Invalid email address or password.");
            }

            return View(model);
        }

        // GET: /Account/Register
        [HttpGet]
        public IActionResult Register(string? returnUrl = null)
        {
            if (_signInManager.IsSignedIn(User))
            {
                return RedirectToAction("Index", "Home");
            }

            ViewData["ReturnUrl"] = returnUrl;
            return View(new RegisterViewModel { ReturnUrl = returnUrl });
        }

        // POST: /Account/Register
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Register(RegisterViewModel model, string? returnUrl = null)
        {
            returnUrl ??= Url.Content("~/");
            ViewData["ReturnUrl"] = returnUrl;

            if (ModelState.IsValid)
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

                    if (Url.IsLocalUrl(returnUrl))
                    {
                        return LocalRedirect(returnUrl);
                    }
                    return RedirectToAction("Index", "Home");
                }

                foreach (var error in result.Errors)
                {
                    ModelState.AddModelError(string.Empty, error.Description);
                }
            }

            return View(model);
        }

        // GET: /Account/ForgotPassword
        [HttpGet]
        public IActionResult ForgotPassword()
        {
            if (_signInManager.IsSignedIn(User))
            {
                return RedirectToAction("Index", "Home");
            }

            return View(new ForgotPasswordViewModel());
        }

        // POST: /Account/ForgotPassword
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ForgotPassword(ForgotPasswordViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            string email = model.Email.Trim().ToLowerInvariant();
            string codeKey = $"VerifyCode_{email}";

            if (!_memoryCache.TryGetValue(codeKey, out string? cachedCode) || string.IsNullOrEmpty(cachedCode))
            {
                ModelState.AddModelError("Code", "Verification code has expired or was not requested. Please request a new code.");
                return View(model);
            }

            if (!string.Equals(cachedCode.Trim(), model.Code.Trim(), StringComparison.Ordinal))
            {
                ModelState.AddModelError("Code", "Invalid verification code. Please check your email and try again.");
                return View(model);
            }

            var user = await _userManager.FindByEmailAsync(email);
            if (user == null)
            {
                ModelState.AddModelError(string.Empty, "No user account was found with this email address.");
                return View(model);
            }

            var resetToken = await _userManager.GeneratePasswordResetTokenAsync(user);
            var result = await _userManager.ResetPasswordAsync(user, resetToken, model.NewPassword);

            if (result.Succeeded)
            {
                _memoryCache.Remove(codeKey);
                _memoryCache.Remove($"VerifyCode_Cooldown_{email}");

                _logger.LogInformation("Password successfully reset for user {Email}", email);
                TempData["SuccessMessage"] = "Your password has been successfully reset. Please sign in with your new password.";
                return RedirectToAction("Login");
            }

            foreach (var error in result.Errors)
            {
                ModelState.AddModelError(string.Empty, error.Description);
            }

            return View(model);
        }

        // POST: /Account/SendVerificationCode
        [HttpPost]
        public async Task<IActionResult> SendVerificationCode(string? email)
        {
            if (string.IsNullOrWhiteSpace(email) && Request.HasJsonContentType())
            {
                try
                {
                    var req = await Request.ReadFromJsonAsync<SendCodeRequest>();
                    email = req?.Email;
                }
                catch
                {
                }
            }

            if (string.IsNullOrWhiteSpace(email) || !new System.ComponentModel.DataAnnotations.EmailAddressAttribute().IsValid(email))
            {
                return Json(new { success = false, message = "Please provide a valid email address." });
            }

            email = email.Trim().ToLowerInvariant();
            string cooldownKey = $"VerifyCode_Cooldown_{email}";

            if (_memoryCache.TryGetValue(cooldownKey, out _))
            {
                return Json(new { success = false, message = "Please wait before requesting another verification code (60s limit)." });
            }

            if (User.Identity?.IsAuthenticated == true)
            {
                var currentUser = await _userManager.GetUserAsync(User);
                if (currentUser != null && !string.Equals(currentUser.Email?.Trim(), email, StringComparison.OrdinalIgnoreCase))
                {
                    return Json(new { success = false, message = "Please provide your own registered account email address." });
                }
            }

            var user = await _userManager.FindByEmailAsync(email);
            if (user == null)
            {
                return Json(new { success = false, message = "No registered account was found with this email address." });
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
                return Json(new { success = true, message = "Verification code has been sent to your email. Valid for 5 minutes." });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to send verification code email to {Email}", email);
                _memoryCache.Remove(cooldownKey);
                return Json(new { success = false, message = "Failed to send email. Please ensure network/SMTP availability or try again shortly." });
            }
        }

        // =========================================================================
        // 1. PROFILE MANAGEMENT (/Account/Profile)
        // =========================================================================
        [HttpGet]
        [Authorize]
        public async Task<IActionResult> Profile(string? tab = null)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null)
            {
                return RedirectToAction("Login");
            }

            ViewData["ActiveTab"] = tab;

            var roles = await _userManager.GetRolesAsync(user);
            string roleName = roles.FirstOrDefault() ?? "Buyer";

            var model = new ProfileViewModel
            {
                UserId = user.Id,
                UserName = user.UserName ?? user.Email ?? string.Empty,
                Email = user.Email ?? string.Empty,
                FullName = user.FullName,
                FirstName = user.FirstName,
                LastName = user.LastName,
                ShopName = user.ShopName,
                PhoneNumber = user.PhoneNumber,
                AvatarUrl = user.AvatarUrl,
                RoleName = roleName,
                CreatedAt = user.CreatedAt,
                ChangePassword = new ChangePasswordViewModel
                {
                    Email = user.Email ?? string.Empty
                }
            };

            return View(model);
        }

        // GET: /Account/UpdateProfile (Safe redirect fallback for refresh)
        [HttpGet]
        [Authorize]
        public IActionResult UpdateProfile() => RedirectToAction("Profile");

        [HttpPost]
        [Authorize]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateProfile(ProfileViewModel model)
        {
            try
            {
                var user = await _userManager.GetUserAsync(User);
                if (user == null)
                {
                    if (Request.Headers["X-Requested-With"] == "XMLHttpRequest")
                        return Json(new { success = false, message = "Session expired. Please sign in again." });
                    return RedirectToAction("Login");
                }

                // 1. Validate and process avatar upload if provided
                if (model.AvatarFile != null && model.AvatarFile.Length > 0)
                {
                    // Frontend and backend limit: <= 2MB (2 * 1024 * 1024 bytes)
                    if (model.AvatarFile.Length > 2 * 1024 * 1024)
                    {
                        string msg = "Avatar file size exceeds the 2MB limit.";
                        if (Request.Headers["X-Requested-With"] == "XMLHttpRequest")
                            return Json(new { success = false, message = msg });
                        ModelState.AddModelError("AvatarFile", msg);
                        model.AvatarUrl = user.AvatarUrl;
                        return View("Profile", model);
                    }

                    // Magic Number Header Check
                    using var stream = model.AvatarFile.OpenReadStream();
                    if (!IsValidImageMagicNumber(stream, out string extension))
                    {
                        string msg = "Invalid image file format. Only JPG, PNG, and WEBP images are supported.";
                        if (Request.Headers["X-Requested-With"] == "XMLHttpRequest")
                            return Json(new { success = false, message = msg });
                        ModelState.AddModelError("AvatarFile", msg);
                        model.AvatarUrl = user.AvatarUrl;
                        return View("Profile", model);
                    }

                    // Safe rename & store into wwwroot/uploads/avatars/
                    string uploadsFolder = Path.Combine(_env.WebRootPath, "uploads", "avatars");
                    if (!Directory.Exists(uploadsFolder))
                    {
                        Directory.CreateDirectory(uploadsFolder);
                    }

                    string uniqueFileName = $"{Guid.NewGuid():N}{extension}";
                    string filePath = Path.Combine(uploadsFolder, uniqueFileName);

                    using (var fileStream = new FileStream(filePath, FileMode.Create))
                    {
                        stream.Position = 0;
                        await stream.CopyToAsync(fileStream);
                    }

                    user.AvatarUrl = $"/uploads/avatars/{uniqueFileName}";
                }

                // 2. Update text fields (personal first/last name)
                user.FirstName = model.FirstName?.Trim();
                user.LastName = model.LastName?.Trim();
                if (!string.IsNullOrWhiteSpace(model.FirstName) || !string.IsNullOrWhiteSpace(model.LastName))
                {
                    user.FullName = $"{model.FirstName} {model.LastName}".Trim();
                }
                else if (!string.IsNullOrWhiteSpace(model.FullName))
                {
                    user.FullName = model.FullName.Trim();
                }

                // 3. Update Seller-exclusive Shop / Store Name
                bool isSeller = User.IsInRole("Seller");
                if (!isSeller)
                {
                    var roles = await _userManager.GetRolesAsync(user);
                    isSeller = roles != null && roles.Contains("Seller");
                }
                if (isSeller)
                {
                    user.ShopName = !string.IsNullOrWhiteSpace(model.ShopName) ? model.ShopName.Trim() : null;
                }

                user.PhoneNumber = model.PhoneNumber?.Trim();

                var updateResult = await _userManager.UpdateAsync(user);
                if (!updateResult.Succeeded)
                {
                    string errorMsg = string.Join(", ", updateResult.Errors.Select(e => e.Description));
                    if (Request.Headers["X-Requested-With"] == "XMLHttpRequest")
                        return Json(new { success = false, message = errorMsg });
                    ModelState.AddModelError(string.Empty, errorMsg);
                    return View("Profile", model);
                }

                _logger.LogInformation("Profile updated successfully for user {Email}", user.Email);

                string displayName = !string.IsNullOrWhiteSpace(user.FirstName)
                    ? user.FirstName
                    : (!string.IsNullOrWhiteSpace(user.FullName) ? user.FullName.Split(' ')[0] : user.UserName?.Split('@')[0] ?? "Collector");

                if (Request.Headers["X-Requested-With"] == "XMLHttpRequest")
                {
                    return Json(new
                    {
                        success = true,
                        message = "Profile details updated successfully.",
                        avatarUrl = user.AvatarUrl,
                        displayName = displayName,
                        shopName = user.ShopName
                    });
                }

                TempData["SuccessMessage"] = "Profile details updated successfully.";
                return RedirectToAction("Profile");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Profile update exception");
                if (Request.Headers["X-Requested-With"] == "XMLHttpRequest")
                {
                    return Json(new { success = false, message = "Error saving profile: " + ex.Message });
                }
                ModelState.AddModelError(string.Empty, "An error occurred while saving your profile. Please try again.");
                return View("Profile", model);
            }
        }

        // =========================================================================
        // 2. CHANGE PASSWORD (/Account/ChangePassword)
        // =========================================================================
        [HttpPost]
        [Authorize]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ChangePassword(ChangePasswordViewModel model)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null)
            {
                if (Request.Headers["X-Requested-With"] == "XMLHttpRequest")
                    return Json(new { success = false, message = "Session expired. Please sign in again." });
                return RedirectToAction("Login");
            }

            // 1. Validate email matches current logged-in user
            if (string.IsNullOrWhiteSpace(model.Email) ||
                !string.Equals(user.Email?.Trim(), model.Email.Trim(), StringComparison.OrdinalIgnoreCase))
            {
                string emailMismatch = "The entered email address does not match your registered account email.";
                if (Request.Headers["X-Requested-With"] == "XMLHttpRequest")
                    return Json(new { success = false, message = emailMismatch });
                TempData["ErrorMessage"] = emailMismatch;
                return RedirectToAction("Profile", new { tab = "password" });
            }

            // 2. Validate Current Password is provided
            if (string.IsNullOrWhiteSpace(model.OldPassword))
            {
                string currentPwdRequired = "Current password is required.";
                if (Request.Headers["X-Requested-With"] == "XMLHttpRequest")
                    return Json(new { success = false, message = currentPwdRequired });
                TempData["ErrorMessage"] = currentPwdRequired;
                return RedirectToAction("Profile", new { tab = "password" });
            }

            // 3. Validate Verification Code from MemoryCache
            string email = model.Email.Trim().ToLowerInvariant();
            string codeKey = $"VerifyCode_{email}";

            if (string.IsNullOrWhiteSpace(model.Code))
            {
                string codeRequired = "Verification code is required. Please click 'Send a verification code' and enter the 6-digit code.";
                if (Request.Headers["X-Requested-With"] == "XMLHttpRequest")
                    return Json(new { success = false, message = codeRequired });
                TempData["ErrorMessage"] = codeRequired;
                return RedirectToAction("Profile", new { tab = "password" });
            }

            if (!_memoryCache.TryGetValue(codeKey, out string? cachedCode) || string.IsNullOrEmpty(cachedCode))
            {
                string codeExpired = "Verification code has expired or was not requested. Please request a new code.";
                if (Request.Headers["X-Requested-With"] == "XMLHttpRequest")
                    return Json(new { success = false, message = codeExpired });
                TempData["ErrorMessage"] = codeExpired;
                return RedirectToAction("Profile", new { tab = "password" });
            }

            if (!string.Equals(cachedCode.Trim(), model.Code.Trim(), StringComparison.Ordinal))
            {
                string codeInvalid = "Invalid verification code. Please check your email and try again.";
                if (Request.Headers["X-Requested-With"] == "XMLHttpRequest")
                    return Json(new { success = false, message = codeInvalid });
                TempData["ErrorMessage"] = codeInvalid;
                return RedirectToAction("Profile", new { tab = "password" });
            }

            // 4. Strict Password Complexity Constraint (8-20 chars, uppercase, lowercase, numbers, symbols, no spaces)
            const string standardError = "Password must be between 8-20 characters, containing uppercase, lowercase, numbers, special characters, and NO spaces.";

            if (string.IsNullOrWhiteSpace(model.NewPassword) ||
                model.NewPassword.Length < 8 ||
                model.NewPassword.Length > 20 ||
                !PasswordRegex.IsMatch(model.NewPassword))
            {
                if (Request.Headers["X-Requested-With"] == "XMLHttpRequest")
                    return Json(new { success = false, message = standardError });
                ModelState.AddModelError("NewPassword", standardError);
                return RedirectToAction("Profile", new { tab = "password" });
            }

            if (model.NewPassword != model.ConfirmPassword)
            {
                string mismatchError = "The new password and confirmation password do not match.";
                if (Request.Headers["X-Requested-With"] == "XMLHttpRequest")
                    return Json(new { success = false, message = mismatchError });
                ModelState.AddModelError("ConfirmPassword", mismatchError);
                return RedirectToAction("Profile", new { tab = "password" });
            }

            // 5. Verify old password and change
            var changeResult = await _userManager.ChangePasswordAsync(user, model.OldPassword, model.NewPassword);
            if (!changeResult.Succeeded)
            {
                string errorDesc = changeResult.Errors.FirstOrDefault()?.Description ?? "Current password verification failed.";
                if (changeResult.Errors.Any(e => e.Code.Contains("PasswordMismatch", StringComparison.OrdinalIgnoreCase)))
                {
                    errorDesc = "Incorrect current password. Please enter your valid current password.";
                }
                if (Request.Headers["X-Requested-With"] == "XMLHttpRequest")
                    return Json(new { success = false, message = errorDesc });

                TempData["ErrorMessage"] = errorDesc;
                return RedirectToAction("Profile", new { tab = "password" });
            }

            // 6. Invalidate verification code and cooldown in cache
            _memoryCache.Remove(codeKey);
            _memoryCache.Remove($"VerifyCode_Cooldown_{email}");

            // 7. Invalidate old security stamp and refresh sign-in
            await _userManager.UpdateSecurityStampAsync(user);
            await _signInManager.RefreshSignInAsync(user);

            _logger.LogInformation("Security Audit: Password changed successfully for user {Email}", user.Email);

            if (Request.Headers["X-Requested-With"] == "XMLHttpRequest")
            {
                return Json(new { success = true, message = "Password changed successfully! Security credentials updated." });
            }

            TempData["SuccessMessage"] = "Password changed successfully!";
            return RedirectToAction("Profile", new { tab = "password" });
        }

        // =========================================================================
        // 3. ADDRESS BOOK MANAGEMENT (/Account/Addresses)
        // =========================================================================
        [HttpGet]
        [Authorize]
        public async Task<IActionResult> Addresses()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null)
            {
                return RedirectToAction("Login");
            }

            var addresses = await _db.UserAddresses
                .Where(a => a.UserId == user.Id && !a.IsDeleted)
                .OrderByDescending(a => a.IsDefault)
                .ThenByDescending(a => a.CreatedAt)
                .ToListAsync();

            var vm = new AddressListViewModel
            {
                Addresses = addresses,
                NewAddress = new AddressViewModel()
            };

            return View(vm);
        }

        [HttpPost]
        [Authorize]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddAddress([Bind(Prefix = "NewAddress")] AddressViewModel? newAddress, AddressViewModel? model)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return RedirectToAction("Login");

            var targetModel = (newAddress != null && !string.IsNullOrWhiteSpace(newAddress.RecipientName)) ? newAddress : model;
            if (targetModel == null || string.IsNullOrWhiteSpace(targetModel.RecipientName) || string.IsNullOrWhiteSpace(targetModel.AddressLine1))
            {
                TempData["ErrorMessage"] = "Please fill in all address fields correctly.";
                return RedirectToAction("Addresses");
            }

            using var transaction = await _db.Database.BeginTransactionAsync();
            try
            {
                var existingCount = await _db.UserAddresses.CountAsync(a => a.UserId == user.Id && !a.IsDeleted);
                bool shouldBeDefault = targetModel.IsDefault || existingCount == 0;

                if (shouldBeDefault)
                {
                    var existingAddresses = await _db.UserAddresses.Where(a => a.UserId == user.Id).ToListAsync();
                    foreach (var addr in existingAddresses)
                    {
                        addr.IsDefault = false;
                    }
                }

                string detailCombined = $"{targetModel.AddressLine1}, {(string.IsNullOrWhiteSpace(targetModel.AddressLine2) ? "" : targetModel.AddressLine2 + ", ")}{targetModel.City}, {targetModel.PostalCode}".Trim();

                var newAddressEntity = new UserAddress
                {
                    UserId = user.Id,
                    RecipientName = targetModel.RecipientName.Trim(),
                    ReceiverName = targetModel.RecipientName.Trim(),
                    Phone = targetModel.Phone.Trim(),
                    AddressLine1 = targetModel.AddressLine1.Trim(),
                    AddressLine2 = targetModel.AddressLine2?.Trim(),
                    City = targetModel.City.Trim(),
                    PostalCode = targetModel.PostalCode.Trim().ToUpperInvariant(),
                    DetailAddress = detailCombined,
                    IsDefault = shouldBeDefault,
                    IsDeleted = false,
                    CreatedAt = DateTime.UtcNow
                };

                await _db.UserAddresses.AddAsync(newAddressEntity);
                await _db.SaveChangesAsync();
                await transaction.CommitAsync();

                TempData["SuccessMessage"] = "Shipping address added successfully.";
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                _logger.LogError(ex, "Failed to add shipping address for user {UserId}", user.Id);
                TempData["ErrorMessage"] = "Failed to save address. Please try again.";
            }

            return RedirectToAction("Addresses");
        }

        [HttpPost]
        [Authorize]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateAddress(AddressViewModel model)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return RedirectToAction("Login");

            if (!ModelState.IsValid)
            {
                TempData["ErrorMessage"] = "Please check address fields.";
                return RedirectToAction("Addresses");
            }

            using var transaction = await _db.Database.BeginTransactionAsync();
            try
            {
                var address = await _db.UserAddresses.FirstOrDefaultAsync(a => a.Id == model.Id && a.UserId == user.Id && !a.IsDeleted);
                if (address == null)
                {
                    return NotFound();
                }

                if (model.IsDefault)
                {
                    var existingAddresses = await _db.UserAddresses.Where(a => a.UserId == user.Id).ToListAsync();
                    foreach (var addr in existingAddresses)
                    {
                        addr.IsDefault = false;
                    }
                }

                address.RecipientName = model.RecipientName.Trim();
                address.ReceiverName = model.RecipientName.Trim();
                address.Phone = model.Phone.Trim();
                address.AddressLine1 = model.AddressLine1.Trim();
                address.AddressLine2 = model.AddressLine2?.Trim();
                address.City = model.City.Trim();
                address.PostalCode = model.PostalCode.Trim().ToUpperInvariant();
                address.DetailAddress = $"{model.AddressLine1}, {(string.IsNullOrWhiteSpace(model.AddressLine2) ? "" : model.AddressLine2 + ", ")}{model.City}, {model.PostalCode}".Trim();
                if (model.IsDefault) address.IsDefault = true;
                address.UpdatedAt = DateTime.UtcNow;

                await _db.SaveChangesAsync();
                await transaction.CommitAsync();

                TempData["SuccessMessage"] = "Shipping address updated successfully.";
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                _logger.LogError(ex, "Failed to update address {AddressId}", model.Id);
                TempData["ErrorMessage"] = "Failed to update address.";
            }

            return RedirectToAction("Addresses");
        }

        [HttpPost]
        [Authorize]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SetDefaultAddress(long id)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return RedirectToAction("Login");

            using var transaction = await _db.Database.BeginTransactionAsync();
            try
            {
                var addresses = await _db.UserAddresses.Where(a => a.UserId == user.Id && !a.IsDeleted).ToListAsync();
                var target = addresses.FirstOrDefault(a => a.Id == id);
                if (target == null)
                {
                    return NotFound();
                }

                foreach (var addr in addresses)
                {
                    addr.IsDefault = (addr.Id == id);
                }

                await _db.SaveChangesAsync();
                await transaction.CommitAsync();

                TempData["SuccessMessage"] = "Default shipping destination updated.";
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                _logger.LogError(ex, "Failed to set default address {AddressId}", id);
                TempData["ErrorMessage"] = "Failed to update default address.";
            }

            return RedirectToAction("Addresses");
        }

        [HttpPost]
        [Authorize]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteAddress(long id)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return RedirectToAction("Login");

            using var transaction = await _db.Database.BeginTransactionAsync();
            try
            {
                var address = await _db.UserAddresses.FirstOrDefaultAsync(a => a.Id == id && a.UserId == user.Id && !a.IsDeleted);
                if (address == null)
                {
                    return NotFound();
                }

                address.IsDeleted = true;
                address.UpdatedAt = DateTime.UtcNow;

                // If deleted was default, make the most recent non-deleted address the default
                if (address.IsDefault)
                {
                    address.IsDefault = false;
                    var remaining = await _db.UserAddresses
                        .Where(a => a.UserId == user.Id && !a.IsDeleted && a.Id != id)
                        .OrderByDescending(a => a.CreatedAt)
                        .FirstOrDefaultAsync();

                    if (remaining != null)
                    {
                        remaining.IsDefault = true;
                    }
                }

                await _db.SaveChangesAsync();
                await transaction.CommitAsync();

                TempData["SuccessMessage"] = "Address removed from address book.";
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                _logger.LogError(ex, "Failed to delete address {AddressId}", id);
                TempData["ErrorMessage"] = "Failed to delete address.";
            }

            return RedirectToAction("Addresses");
        }

        // POST: /Account/Logout
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Logout()
        {
            await _signInManager.SignOutAsync();
            _logger.LogInformation("User logged out.");
            return RedirectToAction("Index", "Home");
        }

        // GET: /Account/AccessDenied
        [HttpGet]
        public IActionResult AccessDenied()
        {
            return View();
        }

        // Helper: Validate image Magic Number
        private static bool IsValidImageMagicNumber(Stream stream, out string extension)
        {
            extension = string.Empty;
            if (stream.Length < 12) return false;

            byte[] header = new byte[12];
            long originalPos = stream.Position;
            stream.Position = 0;
            int read = stream.Read(header, 0, 12);
            stream.Position = originalPos;

            if (read < 12) return false;

            // JPEG / JPG: FF D8 FF
            if (header[0] == 0xFF && header[1] == 0xD8 && header[2] == 0xFF)
            {
                extension = ".jpg";
                return true;
            }

            // PNG: 89 50 4E 47 0D 0A 1A 0A
            if (header[0] == 0x89 && header[1] == 0x50 && header[2] == 0x4E && header[3] == 0x47 &&
                header[4] == 0x0D && header[5] == 0x0A && header[6] == 0x1A && header[7] == 0x0A)
            {
                extension = ".png";
                return true;
            }

            // WEBP: RIFF....WEBP (52 49 46 46 .... 57 45 42 50)
            if (header[0] == 0x52 && header[1] == 0x49 && header[2] == 0x46 && header[3] == 0x46 &&
                header[8] == 0x57 && header[9] == 0x45 && header[10] == 0x42 && header[11] == 0x50)
            {
                extension = ".webp";
                return true;
            }

            return false;
        }

        // =========================================================================
        // 5. BUYER ORDER TRACKING & FULFILLMENT (/Account/MyOrders)
        // =========================================================================
        [HttpGet]
        [Authorize]
        public async Task<IActionResult> MyOrders(string status = "All", int page = 1, int pageSize = 5)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return Challenge();

            if (page < 1) page = 1;
            if (pageSize <= 0) pageSize = 5;

            // Auto-void expired PendingPayment orders (> 1 minute old) and restore inventory
            var expiredOrders = await _db.Orders
                .Include(o => o.OrderItems)
                .Where(o => o.BuyerId == user.Id && o.Status == SD.Order_PendingPayment && o.CreatedAt < DateTime.UtcNow.AddMinutes(-1))
                .ToListAsync();

            if (expiredOrders.Any())
            {
                foreach (var expOrder in expiredOrders)
                {
                    expOrder.Status = SD.Order_Closed;
                    foreach (var item in expOrder.OrderItems)
                    {
                        var vinyl = await _db.MusicVinyls.FirstOrDefaultAsync(v => v.Id == item.VinylId);
                        if (vinyl != null)
                        {
                            vinyl.Stock += item.Quantity;
                        }
                    }
                }
                await _db.SaveChangesAsync();
                _logger.LogInformation("Auto-voided {Count} expired PendingPayment orders for buyer {BuyerId}", expiredOrders.Count, user.Id);
            }

            int totalReviews = await _db.Reviews.CountAsync(r => r.UserId == user.Id);
            int allOrdersCount = await _db.Orders.CountAsync(o => o.BuyerId == user.Id);
            int pendingPaymentCount = await _db.Orders.CountAsync(o => o.BuyerId == user.Id && o.Status == SD.Order_PendingPayment);
            ViewBag.PendingPaymentCount = pendingPaymentCount;

            if (string.Equals(status, "Reviewed", StringComparison.OrdinalIgnoreCase))
            {
                var reviewQuery = _db.Reviews
                    .Include(r => r.Vinyl)
                    .Include(r => r.Order)
                        .ThenInclude(o => o.OrderItems)
                    .Where(r => r.UserId == user.Id)
                    .OrderByDescending(r => r.CreatedAt);

                var reviews = await reviewQuery
                    .Skip((page - 1) * pageSize)
                    .Take(pageSize)
                    .ToListAsync();

                var reviewedItems = reviews.Select(r =>
                {
                    var orderItem = r.Order?.OrderItems?.FirstOrDefault(oi => oi.VinylId == r.VinylId);
                    var photos = new List<string>();
                    if (!string.IsNullOrWhiteSpace(r.ImageUrls))
                    {
                        try
                        {
                            photos = System.Text.Json.JsonSerializer.Deserialize<List<string>>(r.ImageUrls) ?? new List<string>();
                        }
                        catch { }
                    }

                    return new BuyerReviewedItemVM
                    {
                        ReviewId = r.Id,
                        OrderId = r.OrderId,
                        OrderNo = r.Order?.OrderNo ?? $"ORD-#{r.OrderId}",
                        VinylId = r.VinylId,
                        Title = orderItem?.TitleSnapshot ?? r.Vinyl?.Title ?? "Collector Vinyl Pressing",
                        Price = orderItem?.PriceSnapshot ?? r.Vinyl?.Price ?? 0m,
                        ImageUrl = orderItem?.ImageSnapshot ?? r.Vinyl?.CoverImage ?? "/images/popfetti-logo.png",
                        Rating = r.Rating,
                        CommentText = r.CommentText,
                        ReviewPhotos = photos,
                        ReviewDate = r.CreatedAt
                    };
                }).ToList();

                var vm = new MyOrdersVM
                {
                    Orders = new List<BuyerOrderCardVM>(),
                    ReviewedItems = reviewedItems,
                    StatusFilter = "Reviewed",
                    TotalOrders = allOrdersCount,
                    TotalReviews = totalReviews,
                    PageIndex = page,
                    PageSize = pageSize
                };

                return View(vm);
            }

            var query = _db.Orders
                .Include(o => o.OrderItems)
                    .ThenInclude(oi => oi.Vinyl)
                .Where(o => o.BuyerId == user.Id)
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(status) && !string.Equals(status, "All", StringComparison.OrdinalIgnoreCase))
            {
                if (status == "PendingShipment")
                {
                    query = query.Where(o => o.Status == "PendingShipment" || o.Status == "Paid");
                }
                else
                {
                    query = query.Where(o => o.Status == status);
                }
            }

            int totalOrders = await query.CountAsync();

            var orders = await query
                .OrderByDescending(o => o.CreatedAt)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            var orderIds = orders.Select(o => o.Id).ToList();
            var userReviews = await _db.Reviews
                .Where(r => r.UserId == user.Id && orderIds.Contains(r.OrderId))
                .Select(r => new { r.OrderId, r.VinylId })
                .ToListAsync();

            var orderCards = orders.Select(o => new BuyerOrderCardVM
            {
                Id = o.Id,
                OrderNo = o.OrderNo,
                TotalAmount = o.TotalAmount,
                ShippingFee = o.ShippingFee,
                Status = o.Status,
                ReceiverName = o.ReceiverName,
                ReceiverPhone = o.ReceiverPhone,
                ReceiverAddress = o.ReceiverAddress,
                Carrier = o.Carrier,
                TrackingNumber = o.TrackingNumber,
                PayTime = o.PayTime,
                ShipTime = o.ShipTime,
                CompleteTime = o.CompleteTime,
                CreatedAt = o.CreatedAt,
                Items = o.OrderItems.Select(oi => new BuyerOrderItemVM
                {
                    Id = oi.Id,
                    VinylId = oi.VinylId,
                    Title = oi.TitleSnapshot,
                    Price = oi.PriceSnapshot,
                    Quantity = oi.Quantity,
                    Subtotal = oi.Subtotal,
                    ImageUrl = oi.ImageSnapshot ?? oi.Vinyl?.CoverImage ?? "/images/popfetti-logo.png",
                    HasReviewed = userReviews.Any(r => r.OrderId == o.Id && r.VinylId == oi.VinylId)
                }).ToList()
            }).ToList();

            var orderVm = new MyOrdersVM
            {
                Orders = orderCards,
                ReviewedItems = new List<BuyerReviewedItemVM>(),
                StatusFilter = status,
                TotalOrders = totalOrders,
                TotalReviews = totalReviews,
                PageIndex = page,
                PageSize = pageSize
            };

            return View(orderVm);
        }

        // POST: Confirm Receipt (Buyer Confirm Receipt)
        [HttpPost]
        [Authorize]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ConfirmReceipt(long orderId)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return Challenge();

            var order = await _db.Orders
                .Include(o => o.OrderItems)
                .FirstOrDefaultAsync(o => o.Id == orderId && o.BuyerId == user.Id);
            if (order == null)
            {
                return Json(new { success = false, message = "Order not found or unauthorized." });
            }

            if (order.Status != SD.Order_Shipped)
            {
                return Json(new { success = false, message = $"Order is in '{order.Status}' status and cannot be confirmed." });
            }

            order.Status = SD.Order_Completed;
            order.CompleteTime = DateTime.UtcNow;
            await _db.SaveChangesAsync();

            _logger.LogInformation("Buyer {UserId} confirmed receipt of Order #{OrderNo}", user.Id, order.OrderNo);

            var firstItem = order.OrderItems.FirstOrDefault();

            return Json(new
            {
                success = true,
                message = "Receipt confirmed! Order has been completed. You can now share your review and impressions.",
                completedAt = order.CompleteTime?.ToString("MMM dd, yyyy HH:mm"),
                firstVinylId = firstItem?.VinylId,
                firstVinylTitle = firstItem?.TitleSnapshot,
                firstVinylCover = firstItem?.ImageSnapshot
            });
        }

        // POST: /Account/PayPendingOrder
        [HttpPost]
        [Authorize]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> PayPendingOrder(long orderId)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return Challenge();

            var order = await _db.Orders
                .Include(o => o.OrderItems)
                .FirstOrDefaultAsync(o => o.Id == orderId && o.BuyerId == user.Id);

            if (order == null)
            {
                return Json(new { success = false, message = "Order not found or unauthorized." });
            }

            if (order.Status != SD.Order_PendingPayment)
            {
                return Json(new { success = false, message = $"Order is in '{order.Status}' status and cannot be paid." });
            }

            // Check if 1-minute expiration exceeded
            if (DateTime.UtcNow > order.CreatedAt.AddMinutes(1))
            {
                order.Status = SD.Order_Closed;
                foreach (var item in order.OrderItems)
                {
                    var vinyl = await _db.MusicVinyls.FirstOrDefaultAsync(v => v.Id == item.VinylId);
                    if (vinyl != null)
                    {
                        vinyl.Stock += item.Quantity;
                    }
                }
                await _db.SaveChangesAsync();

                return Json(new
                {
                    success = false,
                    expired = true,
                    message = "This order exceeded the 1-minute payment limit and has been automatically voided."
                });
            }

            order.Status = SD.Order_PendingShipment;
            order.PayTime = DateTime.UtcNow;
            await _db.SaveChangesAsync();

            _logger.LogInformation("Buyer {UserId} completed payment for Pending Order #{OrderNo}", user.Id, order.OrderNo);

            return Json(new
            {
                success = true,
                message = "Payment Successful! Order is now queued for packaging.",
                orderNo = order.OrderNo,
                totalPaid = $"£{order.TotalAmount:0.00}",
                paidAt = order.PayTime?.ToString("MMM dd, yyyy HH:mm")
            });
        }

        // POST: /Account/CancelPendingOrder
        [HttpPost]
        [Authorize]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CancelPendingOrder(long orderId)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return Challenge();

            var order = await _db.Orders
                .Include(o => o.OrderItems)
                .FirstOrDefaultAsync(o => o.Id == orderId && o.BuyerId == user.Id);

            if (order == null)
            {
                return Json(new { success = false, message = "Order not found or unauthorized." });
            }

            if (order.Status != SD.Order_PendingPayment)
            {
                return Json(new { success = false, message = $"Only Pending Payment orders can be cancelled. Current status: '{order.Status}'." });
            }

            order.Status = SD.Order_Closed;
            foreach (var item in order.OrderItems)
            {
                var vinyl = await _db.MusicVinyls.FirstOrDefaultAsync(v => v.Id == item.VinylId);
                if (vinyl != null)
                {
                    vinyl.Stock += item.Quantity;
                }
            }

            await _db.SaveChangesAsync();

            _logger.LogInformation("Buyer {UserId} cancelled Pending Order #{OrderNo}", user.Id, order.OrderNo);

            return Json(new
            {
                success = true,
                message = $"Order #{order.OrderNo} has been cancelled and stock released."
            });
        }


        // GET: Universal Logistics Tracking API with 5-Node Dynamic Algorithm
        [HttpGet]
        public async Task<IActionResult> GetOrderTracking(long orderId)
        {
            var order = await _db.Orders
                .Include(o => o.OrderItems)
                    .ThenInclude(oi => oi.Vinyl)
                .Include(o => o.Buyer)
                .FirstOrDefaultAsync(o => o.Id == orderId);

            if (order == null)
            {
                return Json(new { success = false, message = "Order not found." });
            }

            string originLocation = order.OrderItems.FirstOrDefault()?.Vinyl?.OriginLocation ?? "London, UK";
            if (string.IsNullOrWhiteSpace(originLocation)) originLocation = "London, UK";

            string carrier = string.IsNullOrWhiteSpace(order.Carrier) ? "Royal Mail" : order.Carrier;
            string trackingNumber = string.IsNullOrWhiteSpace(order.TrackingNumber) ? "Pending Fulfillment" : order.TrackingNumber;
            string officialUrl = "https://www.royalmail.com";

            // Extract buyer city and postal code from receiver address or user
            string buyerCity = "London";
            string buyerPostalCode = "UK";
            if (!string.IsNullOrWhiteSpace(order.ReceiverAddress))
            {
                var addrParts = order.ReceiverAddress.Split(new[] { ',', '-' }, StringSplitOptions.RemoveEmptyEntries);
                if (addrParts.Length >= 2)
                {
                    buyerCity = addrParts[^2].Trim();
                    buyerPostalCode = addrParts[^1].Trim();
                }
                else
                {
                    buyerCity = order.ReceiverAddress.Trim();
                }
            }

            var now = DateTime.UtcNow;
            var shippedAt = order.ShipTime;
            var completedAt = order.CompleteTime;
            bool isCompleted = string.Equals(order.Status, "Completed", StringComparison.OrdinalIgnoreCase);
            bool isShipped = string.Equals(order.Status, "Shipped", StringComparison.OrdinalIgnoreCase) || isCompleted;

            // Rule 3: Now >= shipped_at + 15 seconds OR Completed (Dynamic 15s station update simulation)
            bool node3Reached = false;
            DateTime? node3Time = null;
            if (shippedAt.HasValue)
            {
                node3Reached = isCompleted || (now >= shippedAt.Value.AddSeconds(15));
                node3Time = shippedAt.Value.AddSeconds(15);
                if (isCompleted && completedAt.HasValue && node3Time > completedAt.Value)
                {
                    node3Time = shippedAt.Value.AddSeconds(Math.Max(5, (completedAt.Value - shippedAt.Value).TotalSeconds * 0.3));
                }
            }

            // Rule 4: Now >= shipped_at + 30 seconds OR Completed (Next station in 15 seconds)
            bool node4Reached = false;
            DateTime? node4Time = null;
            if (shippedAt.HasValue)
            {
                node4Reached = isCompleted || (now >= shippedAt.Value.AddSeconds(30));
                node4Time = shippedAt.Value.AddSeconds(30);
                if (isCompleted && completedAt.HasValue && node4Time > completedAt.Value)
                {
                    node4Time = shippedAt.Value.AddSeconds(Math.Max(10, (completedAt.Value - shippedAt.Value).TotalSeconds * 0.7));
                }
            }

            // Rule 5: Only when buyer clicks confirm receipt (Completed)
            bool node5Reached = isCompleted && completedAt.HasValue;

            // Determine current active node (pulsing glow on highest reached step)
            int currentActiveStep = 1;
            if (node5Reached) currentActiveStep = 5;
            else if (node4Reached) currentActiveStep = 4;
            else if (node3Reached) currentActiveStep = 3;
            else if (isShipped) currentActiveStep = 2;

            var nodes = new List<TimelineNodeVM>
            {
                new TimelineNodeVM
                {
                    StepIndex = 1,
                    Title = "Order Packaged & Acoustic Verified",
                    Description = "Order confirmed. Acoustic protective packaging completed at merchant warehouse.",
                    FormattedTime = (order.PayTime ?? order.CreatedAt).ToString("MMM dd, yyyy HH:mm:ss"),
                    IsReached = true,
                    IsCurrentActive = (currentActiveStep == 1),
                    IsFutureEstimated = false
                },
                new TimelineNodeVM
                {
                    StepIndex = 2,
                    Title = $"Handed Over to Carrier [{carrier}]",
                    Description = $"Parcel picked up by [{carrier}] (Tracking: {trackingNumber}) and departed from [{originLocation}].",
                    FormattedTime = shippedAt?.ToString("MMM dd, yyyy HH:mm:ss") ?? (isShipped ? now.ToString("MMM dd, yyyy HH:mm:ss") : "Estimated Next Step"),
                    IsReached = isShipped,
                    IsCurrentActive = (currentActiveStep == 2),
                    IsFutureEstimated = !isShipped
                },
                new TimelineNodeVM
                {
                    StepIndex = 3,
                    Title = "Departed Regional Sorting Hub",
                    Description = $"Processed at [{originLocation}] Regional Distribution Hub. In transit to destination [{buyerCity}].",
                    FormattedTime = node3Reached ? node3Time?.ToString("MMM dd, yyyy HH:mm:ss") ?? "" : "Estimated Next Step (+15s)",
                    IsReached = node3Reached,
                    IsCurrentActive = (currentActiveStep == 3),
                    IsFutureEstimated = !node3Reached
                },
                new TimelineNodeVM
                {
                    StepIndex = 4,
                    Title = "Arrival at Local Delivery Depot & Out for Delivery",
                    Description = $"Arrived at local delivery depot in [{buyerCity}, {buyerPostalCode}]. Courier is out for delivery.",
                    FormattedTime = node4Reached ? node4Time?.ToString("MMM dd, yyyy HH:mm:ss") ?? "" : "Estimated Next Step (+30s)",
                    IsReached = node4Reached,
                    IsCurrentActive = (currentActiveStep == 4),
                    IsFutureEstimated = !node4Reached
                },
                new TimelineNodeVM
                {
                    StepIndex = 5,
                    Title = "Delivered & Signed",
                    Description = $"Delivered. Parcel signed and confirmed receipt by [{order.ReceiverName}].",
                    FormattedTime = node5Reached ? completedAt?.ToString("MMM dd, yyyy HH:mm:ss") ?? "" : "Awaiting Collector Confirmation",
                    IsReached = node5Reached,
                    IsCurrentActive = (currentActiveStep == 5),
                    IsFutureEstimated = !node5Reached
                }
            };

            // Order in reverse chronological: newest at top
            nodes.Reverse();

            return Json(new
            {
                success = true,
                tracking = new
                {
                    orderId = order.Id,
                    orderNo = order.OrderNo,
                    carrier = carrier,
                    trackingNumber = trackingNumber,
                    officialTrackingUrl = officialUrl,
                    originLocation = originLocation,
                    destinationCity = buyerCity,
                    destinationPostalCode = buyerPostalCode,
                    recipientName = order.ReceiverName,
                    status = order.Status,
                    shippedAt = shippedAt?.ToString("MMM dd, yyyy HH:mm"),
                    completedAt = completedAt?.ToString("MMM dd, yyyy HH:mm"),
                    nodes = nodes
                }
            });
        }

        // POST: Submit Review for Order Item
        [HttpPost]
        [Authorize]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SubmitReview(SubmitReviewRequest request)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return Challenge();

            if (!ModelState.IsValid)
            {
                var error = ModelState.Values.SelectMany(v => v.Errors).FirstOrDefault()?.ErrorMessage ?? "Invalid review data.";
                return Json(new { success = false, message = error });
            }

            var order = await _db.Orders
                .Include(o => o.OrderItems)
                .FirstOrDefaultAsync(o => o.Id == request.OrderId && o.BuyerId == user.Id);

            if (order == null || order.Status != SD.Order_Completed)
            {
                return Json(new { success = false, message = "Reviews can only be submitted for completed orders." });
            }

            bool itemBelongs = order.OrderItems.Any(oi => oi.VinylId == request.VinylId);
            if (!itemBelongs)
            {
                return Json(new { success = false, message = "This vinyl is not part of the specified order." });
            }

            // Check if already reviewed (allows buyers to append additional reviews anytime)
            bool alreadyReviewed = await _db.Reviews.AnyAsync(r => r.OrderId == request.OrderId && r.VinylId == request.VinylId && r.UserId == user.Id);
            string successMessage = alreadyReviewed
                ? "Thank you! Your additional review has been successfully published."
                : "Thank you! Your vinyl review and acoustic impressions have been published.";

            var photoUrls = new List<string>();

            // 1. Process uploaded photo files (up to 3 photos)
            if (request.PhotoFiles != null && request.PhotoFiles.Count > 0)
            {
                string uploadsFolder = Path.Combine(_env.WebRootPath, "uploads", "reviews");
                if (!Directory.Exists(uploadsFolder))
                {
                    Directory.CreateDirectory(uploadsFolder);
                }

                foreach (var file in request.PhotoFiles.Take(3))
                {
                    if (file.Length > 0 && file.Length <= 4 * 1024 * 1024)
                    {
                        using var stream = file.OpenReadStream();
                        if (IsValidImageMagicNumber(stream, out string extension))
                        {
                            string uniqueFileName = $"{Guid.NewGuid():N}{extension}";
                            string filePath = Path.Combine(uploadsFolder, uniqueFileName);
                            using (var fileStream = new FileStream(filePath, FileMode.Create))
                            {
                                stream.Position = 0;
                                await stream.CopyToAsync(fileStream);
                            }
                            photoUrls.Add($"/uploads/reviews/{uniqueFileName}");
                        }
                    }
                }
            }

            // 2. Process URL input if provided
            if (!string.IsNullOrWhiteSpace(request.ImageUrls))
            {
                var splits = request.ImageUrls.Split(new[] { ',', ';', '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
                foreach (var s in splits)
                {
                    var clean = s.Trim();
                    if (!string.IsNullOrWhiteSpace(clean) && !photoUrls.Contains(clean))
                    {
                        photoUrls.Add(clean);
                    }
                }
            }

            string? finalImageUrls = photoUrls.Count > 0 ? System.Text.Json.JsonSerializer.Serialize(photoUrls) : null;

            var review = new Review
            {
                OrderId = request.OrderId,
                VinylId = request.VinylId,
                UserId = user.Id,
                Rating = request.Rating,
                CommentText = alreadyReviewed
                    ? $"[Additional Review] {request.CommentText.Trim()}"
                    : request.CommentText.Trim(),
                ImageUrls = finalImageUrls,
                CreatedAt = DateTime.UtcNow
            };

            _db.Reviews.Add(review);
            await _db.SaveChangesAsync();

            _logger.LogInformation("Buyer {UserId} submitted review for vinyl #{VinylId} on order #{OrderId} with rating {Rating} (IsAppend: {IsAppend})",
                user.Id, request.VinylId, request.OrderId, request.Rating, alreadyReviewed);

            return Json(new
            {
                success = true,
                message = successMessage
            });
        }
    }
}
