// Author: Leyang Sun (Identity & Security Specialist) | Password Update & Re-authentication ViewModel` |
using System.ComponentModel.DataAnnotations;

namespace Popfetti.Models.ViewModels
{
    public class ForgotPasswordViewModel
    {
        public const string PasswordPattern = @"^(?=.*[a-z])(?=.*[A-Z])(?=.*\d)(?=.*[^a-zA-Z\d\s])\S{8,20}$";
        public const string PasswordPatternMessage = "Password must be 8-20 characters long, include uppercase and lowercase letters, numbers, special characters, and must not contain any spaces.";

        [Required(ErrorMessage = "Email address is required.")]
        [EmailAddress(ErrorMessage = "Please enter a valid email address.")]
        [Display(Name = "Email Address")]
        public string Email { get; set; } = string.Empty;

        [Required(ErrorMessage = "Verification code is required.")]
        [StringLength(6, MinimumLength = 6, ErrorMessage = "Verification code must be exactly 6 digits.")]
        [RegularExpression(@"^\d{6}$", ErrorMessage = "Verification code must be a 6-digit number.")]
        [Display(Name = "Verification Code")]
        public string Code { get; set; } = string.Empty;

        [Required(ErrorMessage = "New password is required.")]
        [StringLength(20, MinimumLength = 8, ErrorMessage = PasswordPatternMessage)]
        [DataType(DataType.Password)]
        [RegularExpression(PasswordPattern, ErrorMessage = PasswordPatternMessage)]
        [Display(Name = "New Password")]
        public string NewPassword { get; set; } = string.Empty;

        [Required(ErrorMessage = "Confirm password is required.")]
        [DataType(DataType.Password)]
        [Display(Name = "Confirm Password")]
        [Compare("NewPassword", ErrorMessage = "The password and confirmation password do not match.")]
        public string ConfirmPassword { get; set; } = string.Empty;
    }

    public class SendCodeRequest
    {
        [Required]
        [EmailAddress]
        public string Email { get; set; } = string.Empty;
    }
}
