// Author: Leyang Sun (Identity & Security Specialist) | User Profile, Avatar Upload, and Address Book Management Service` |
using System.Security.Claims;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using Popfetti.DataAccess.Data;
using Popfetti.Models;
using Popfetti.Models.ViewModels;
using Popfetti.Services.Interfaces;
using Popfetti.Utility;

namespace Popfetti.Services.Implementations
{
    public class UserService : IUserService
    {
        private readonly ApplicationDbContext _db;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly IMemoryCache _memoryCache;
        private readonly ILogger<UserService> _logger;

        private static readonly Regex PasswordRegex = new(
            @"^(?=.*[a-z])(?=.*[A-Z])(?=.*\d)(?=.*[^a-zA-Z\d\s])[^\s]{8,20}$",
            RegexOptions.Compiled);

        public UserService(
            ApplicationDbContext db,
            UserManager<ApplicationUser> userManager,
            IMemoryCache memoryCache,
            ILogger<UserService> logger)
        {
            _db = db;
            _userManager = userManager;
            _memoryCache = memoryCache;
            _logger = logger;
        }

        public async Task<ProfileViewModel?> GetProfileAsync(ClaimsPrincipal userPrincipal, string? tab)
        {
            var user = await _userManager.GetUserAsync(userPrincipal);
            if (user == null) return null;

            var roles = await _userManager.GetRolesAsync(user);
            string roleName = roles.FirstOrDefault() ?? "Buyer";

            return new ProfileViewModel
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
        }

        public async Task<(bool Succeeded, string Message, string? AvatarUrl, string? DisplayName, string? ShopName, string? ErrorMessage)> UpdateProfileAsync(
            ClaimsPrincipal userPrincipal,
            ProfileViewModel model,
            string webRootPath)
        {
            try
            {
                var user = await _userManager.GetUserAsync(userPrincipal);
                if (user == null)
                {
                    return (false, "Session expired. Please sign in again.", null, null, null, "Session expired. Please sign in again.");
                }

                // 1. Validate and process avatar upload if provided
                if (model.AvatarFile != null && model.AvatarFile.Length > 0)
                {
                    if (model.AvatarFile.Length > 2 * 1024 * 1024)
                    {
                        return (false, "Avatar file size exceeds the 2MB limit.", null, null, null, "Avatar file size exceeds the 2MB limit.");
                    }

                    using var stream = model.AvatarFile.OpenReadStream();
                    if (!FileValidator.IsValidImageMagicNumber(stream, out string extension))
                    {
                        return (false, "Invalid image file format. Only JPG, PNG, and WEBP images are supported.", null, null, null, "Invalid image file format. Only JPG, PNG, and WEBP images are supported.");
                    }

                    string uploadsFolder = Path.Combine(webRootPath, "uploads", "avatars");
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

                // 2. Update personal info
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

                // 3. Update seller storefront name if seller
                bool isSeller = userPrincipal.IsInRole("Seller");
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
                    return (false, errorMsg, null, null, null, errorMsg);
                }

                _logger.LogInformation("Profile updated successfully for user {Email}", user.Email);

                string displayName = !string.IsNullOrWhiteSpace(user.FirstName)
                    ? user.FirstName
                    : (!string.IsNullOrWhiteSpace(user.FullName) ? user.FullName.Split(' ')[0] : user.UserName?.Split('@')[0] ?? "Collector");

                return (true, "Profile details updated successfully.", user.AvatarUrl, displayName, user.ShopName, null);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Profile update exception");
                return (false, "Error saving profile: " + ex.Message, null, null, null, ex.Message);
            }
        }

        public async Task<(bool Succeeded, string Message, string? ErrorMessage)> ChangePasswordAsync(ClaimsPrincipal userPrincipal, ChangePasswordViewModel model)
        {
            var user = await _userManager.GetUserAsync(userPrincipal);
            if (user == null)
            {
                return (false, "Session expired. Please sign in again.", "Session expired. Please sign in again.");
            }

            if (string.IsNullOrWhiteSpace(model.Email) ||
                !string.Equals(user.Email?.Trim(), model.Email.Trim(), StringComparison.OrdinalIgnoreCase))
            {
                return (false, "The entered email address does not match your registered account email.", "The entered email address does not match your registered account email.");
            }

            if (string.IsNullOrWhiteSpace(model.OldPassword))
            {
                return (false, "Current password is required.", "Current password is required.");
            }

            string email = model.Email.Trim().ToLowerInvariant();
            string codeKey = $"VerifyCode_{email}";

            if (string.IsNullOrWhiteSpace(model.Code))
            {
                return (false, "Verification code is required. Please click 'Send a verification code' and enter the 6-digit code.", "Verification code is required.");
            }

            if (!_memoryCache.TryGetValue(codeKey, out string? cachedCode) || string.IsNullOrEmpty(cachedCode))
            {
                return (false, "Verification code has expired or was not requested. Please request a new code.", "Verification code has expired.");
            }

            if (!string.Equals(cachedCode.Trim(), model.Code.Trim(), StringComparison.Ordinal))
            {
                return (false, "Invalid verification code. Please check your email and try again.", "Invalid verification code.");
            }

            const string standardError = "Password must be between 8-20 characters, containing uppercase, lowercase, numbers, special characters, and NO spaces.";

            if (string.IsNullOrEmpty(model.NewPassword) || !PasswordRegex.IsMatch(model.NewPassword))
            {
                return (false, standardError, standardError);
            }

            if (model.NewPassword.Contains(' ') || model.NewPassword.Contains('\t') || model.NewPassword.Contains('\n') || model.NewPassword.Contains('\r'))
            {
                return (false, "Password cannot contain spaces or whitespace characters.", "Password cannot contain spaces or whitespace characters.");
            }

            if (string.Equals(model.OldPassword, model.NewPassword, StringComparison.Ordinal))
            {
                return (false, "New password cannot be identical to your current password.", "New password cannot be identical to your current password.");
            }

            var passwordCheck = await _userManager.CheckPasswordAsync(user, model.OldPassword);
            if (!passwordCheck)
            {
                return (false, "Incorrect current password.", "Incorrect current password.");
            }

            var changeResult = await _userManager.ChangePasswordAsync(user, model.OldPassword, model.NewPassword);
            if (!changeResult.Succeeded)
            {
                string errors = string.Join("; ", changeResult.Errors.Select(e => e.Description));
                return (false, errors, errors);
            }

            _memoryCache.Remove(codeKey);
            _memoryCache.Remove($"VerifyCode_Cooldown_{email}");

            _logger.LogInformation("Password changed successfully for user {Email}", user.Email);
            return (true, "Password changed successfully!", null);
        }

        public async Task<AddressListViewModel> GetAddressListAsync(ClaimsPrincipal userPrincipal)
        {
            var user = await _userManager.GetUserAsync(userPrincipal);
            if (user == null) return new AddressListViewModel();

            var addresses = await _db.UserAddresses
                .Where(a => a.UserId == user.Id && !a.IsDeleted)
                .OrderByDescending(a => a.IsDefault)
                .ThenByDescending(a => a.CreatedAt)
                .ToListAsync();

            return new AddressListViewModel
            {
                Addresses = addresses,
                NewAddress = new AddressViewModel()
            };
        }

        public async Task<(bool Succeeded, string? ErrorMessage)> AddAddressAsync(ClaimsPrincipal userPrincipal, AddressViewModel? newAddress, AddressViewModel? model)
        {
            var user = await _userManager.GetUserAsync(userPrincipal);
            if (user == null) return (false, "Unauthorized");

            var targetModel = (newAddress != null && !string.IsNullOrWhiteSpace(newAddress.RecipientName)) ? newAddress : model;
            if (targetModel == null || string.IsNullOrWhiteSpace(targetModel.RecipientName) || string.IsNullOrWhiteSpace(targetModel.AddressLine1))
            {
                return (false, "Please fill in all address fields correctly.");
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

                return (true, null);
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                _logger.LogError(ex, "Failed to add shipping address for user {UserId}", user.Id);
                return (false, "Failed to save address. Please try again.");
            }
        }

        public async Task<(bool Succeeded, string? ErrorMessage)> UpdateAddressAsync(ClaimsPrincipal userPrincipal, AddressViewModel model)
        {
            var user = await _userManager.GetUserAsync(userPrincipal);
            if (user == null) return (false, "Unauthorized");

            using var transaction = await _db.Database.BeginTransactionAsync();
            try
            {
                var address = await _db.UserAddresses.FirstOrDefaultAsync(a => a.Id == model.Id && a.UserId == user.Id && !a.IsDeleted);
                if (address == null)
                {
                    return (false, "Address not found.");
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

                return (true, null);
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                _logger.LogError(ex, "Failed to update address {AddressId}", model.Id);
                return (false, "Failed to update address.");
            }
        }

        public async Task<bool> SetDefaultAddressAsync(ClaimsPrincipal userPrincipal, long addressId)
        {
            var user = await _userManager.GetUserAsync(userPrincipal);
            if (user == null) return false;

            using var transaction = await _db.Database.BeginTransactionAsync();
            try
            {
                var addresses = await _db.UserAddresses.Where(a => a.UserId == user.Id && !a.IsDeleted).ToListAsync();
                var target = addresses.FirstOrDefault(a => a.Id == addressId);
                if (target == null) return false;

                foreach (var addr in addresses)
                {
                    addr.IsDefault = (addr.Id == addressId);
                }

                await _db.SaveChangesAsync();
                await transaction.CommitAsync();
                return true;
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                _logger.LogError(ex, "Failed to set default address {AddressId}", addressId);
                return false;
            }
        }

        public async Task<bool> DeleteAddressAsync(ClaimsPrincipal userPrincipal, long addressId)
        {
            var user = await _userManager.GetUserAsync(userPrincipal);
            if (user == null) return false;

            var address = await _db.UserAddresses.FirstOrDefaultAsync(a => a.Id == addressId && a.UserId == user.Id && !a.IsDeleted);
            if (address == null) return false;

            address.IsDeleted = true;
            await _db.SaveChangesAsync();
            return true;
        }
    }
}
