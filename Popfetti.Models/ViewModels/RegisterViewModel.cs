// Author: Leyang Sun (Identity & Security Specialist) | User Registration Form ViewModel with Strong Password Annotations` |
using System.ComponentModel.DataAnnotations;

namespace Popfetti.Models.ViewModels
{
    public class RegisterViewModel
    {
        public const string PasswordPattern = @"^(?=.*[a-z])(?=.*[A-Z])(?=.*\d)(?=.*[^a-zA-Z\d\s])\S{8,20}$";
        public const string PasswordPatternMessage = "Password must be 8-20 characters long, include uppercase and lowercase letters, numbers, special characters, and must not contain any spaces.";

        [Required(ErrorMessage = "First name is required.")]
        [MaxLength(50, ErrorMessage = "First name cannot exceed 50 characters.")]
        [Display(Name = "First Name")]
        public string FirstName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Last name is required.")]
        [MaxLength(50, ErrorMessage = "Last name cannot exceed 50 characters.")]
        [Display(Name = "Last Name")]
        public string LastName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Email address is required.")]
        [EmailAddress(ErrorMessage = "Please enter a valid email address.")]
        [Display(Name = "Email Address")]
        public string Email { get; set; } = string.Empty;

        [Required(ErrorMessage = "Password is required.")]
        [StringLength(20, MinimumLength = 8, ErrorMessage = PasswordPatternMessage)]
        [DataType(DataType.Password)]
        [RegularExpression(PasswordPattern, ErrorMessage = PasswordPatternMessage)]
        public string Password { get; set; } = string.Empty;

        [Required(ErrorMessage = "Confirm password is required.")]
        [DataType(DataType.Password)]
        [Display(Name = "Confirm Password")]
        [Compare("Password", ErrorMessage = "The password and confirmation password do not match.")]
        public string ConfirmPassword { get; set; } = string.Empty;

        [Required(ErrorMessage = "Please select an account type.")]
        [Display(Name = "Account Type")]
        public string Role { get; set; } = "Buyer";

        public string? ReturnUrl { get; set; }
    }
}
