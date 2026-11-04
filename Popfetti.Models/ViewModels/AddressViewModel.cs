// Author: Leyang Sun (Identity & Security Specialist) | Shipping Address Input & Display ViewModel` |
using System.ComponentModel.DataAnnotations;

namespace Popfetti.Models.ViewModels
{
    public class AddressViewModel
    {
        public long Id { get; set; }

        public string? UserId { get; set; }

        [Required(ErrorMessage = "Recipient name is required.")]
        [StringLength(100, ErrorMessage = "Recipient name cannot exceed 100 characters.")]
        [Display(Name = "Recipient Name")]
        public string RecipientName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Contact phone number is required.")]
        [RegularExpression(@"^(\+?[0-9\s\-()]{7,25})$", ErrorMessage = "Please enter a valid UK or international phone number (e.g. +44 20 7946 0919).")]
        [Display(Name = "Phone Number")]
        public string Phone { get; set; } = string.Empty;

        [Required(ErrorMessage = "Address Line 1 is required.")]
        [StringLength(200, ErrorMessage = "Address Line 1 cannot exceed 200 characters.")]
        [Display(Name = "Address Line 1")]
        public string AddressLine1 { get; set; } = string.Empty;

        [StringLength(200, ErrorMessage = "Address Line 2 cannot exceed 200 characters.")]
        [Display(Name = "Address Line 2 (Optional)")]
        public string? AddressLine2 { get; set; }

        [Required(ErrorMessage = "City / Town is required.")]
        [StringLength(100, ErrorMessage = "City cannot exceed 100 characters.")]
        [Display(Name = "City / Town")]
        public string City { get; set; } = string.Empty;

        [Required(ErrorMessage = "UK Postal code is required.")]
        [RegularExpression(@"^(?i)([Gg][Ii][Rr]\s?0[Aa]{2})|((([A-Za-z][0-9]{1,2})|(([A-Za-z][A-Ha-hJ-Yj-y][0-9]{1,2})|(([A-Za-z][0-9][A-Za-z])|([A-Za-z][A-Ha-hJ-Yj-y][0-9]?[A-Za-z]))))\s?[0-9][A-Za-z]{2})$",
            ErrorMessage = "Please enter a valid UK Postcode (e.g., NW1 6XE, SW1A 1AA, EC1A 1BB).")]
        [Display(Name = "UK Postcode")]
        public string PostalCode { get; set; } = string.Empty;

        [Display(Name = "Set as default shipping address")]
        public bool IsDefault { get; set; }

        public DateTime? CreatedAt { get; set; }
    }

    public class AddressListViewModel
    {
        public List<UserAddress> Addresses { get; set; } = new();
        public AddressViewModel NewAddress { get; set; } = new();
    }
}
