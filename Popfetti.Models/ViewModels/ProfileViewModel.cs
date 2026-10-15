using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;

namespace Popfetti.Models.ViewModels
{
    public class ProfileViewModel
    {
        public string UserId { get; set; } = string.Empty;

        [Display(Name = "Username")]
        public string UserName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Email is required.")]
        [EmailAddress(ErrorMessage = "Invalid email address format.")]
        [Display(Name = "Email Address")]
        public string Email { get; set; } = string.Empty;

        [Display(Name = "Full Name")]
        [MaxLength(100)]
        public string? FullName { get; set; }

        [Display(Name = "First Name")]
        [MaxLength(50)]
        public string? FirstName { get; set; }

        [Display(Name = "Last Name")]
        [MaxLength(50)]
        public string? LastName { get; set; }

        [Display(Name = "Shop / Store Name")]
        [MaxLength(100, ErrorMessage = "Shop name cannot exceed 100 characters.")]
        public string? ShopName { get; set; }

        [Phone(ErrorMessage = "Please provide a valid phone number.")]
        [RegularExpression(@"^(\+?[0-9\s\-()]{7,25})?$", ErrorMessage = "Please provide a valid phone number.")]
        [Display(Name = "Phone Number")]
        public string? PhoneNumber { get; set; }

        [Display(Name = "Current Avatar")]
        public string? AvatarUrl { get; set; }

        [Display(Name = "Account Role")]
        public string RoleName { get; set; } = "Buyer";

        public DateTime CreatedAt { get; set; }

        [Display(Name = "Upload New Avatar")]
        public IFormFile? AvatarFile { get; set; }

        public ChangePasswordViewModel ChangePassword { get; set; } = new();
    }
}
