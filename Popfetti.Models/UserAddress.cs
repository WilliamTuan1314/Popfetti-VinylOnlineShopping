// Author: Leyang Sun (Identity & Security Specialist) | Shipping Address Entity with Foreign Key Isolation` |
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Popfetti.Models
{
    public class UserAddress
    {
        [Key]
        public long Id { get; set; }

        [Required]
        public string UserId { get; set; } = null!;

        [ForeignKey("UserId")]
        public virtual ApplicationUser? User { get; set; }

        [MaxLength(100)]
        public string? RecipientName { get; set; }

        // Backwards compatibility column
        [MaxLength(100)]
        public string ReceiverName { get; set; } = string.Empty;

        [Required]
        [MaxLength(30)]
        public string Phone { get; set; } = string.Empty;

        [MaxLength(200)]
        public string? AddressLine1 { get; set; }

        [MaxLength(200)]
        public string? AddressLine2 { get; set; }

        [MaxLength(100)]
        public string? City { get; set; }

        [MaxLength(30)]
        public string? PostalCode { get; set; }

        // Backwards compatibility column
        [MaxLength(500)]
        public string DetailAddress { get; set; } = string.Empty;

        public bool IsDefault { get; set; } = false;

        public bool IsDeleted { get; set; } = false;

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public DateTime? UpdatedAt { get; set; }

        // Convenience property for recipient display
        [NotMapped]
        public string DisplayRecipient => !string.IsNullOrWhiteSpace(RecipientName) ? RecipientName : ReceiverName;

        // Convenience property for formatted UK address
        [NotMapped]
        public string FormattedAddress
        {
            get
            {
                var parts = new List<string>();
                if (!string.IsNullOrWhiteSpace(AddressLine1)) parts.Add(AddressLine1);
                if (!string.IsNullOrWhiteSpace(AddressLine2)) parts.Add(AddressLine2);
                if (!string.IsNullOrWhiteSpace(City)) parts.Add(City);
                if (!string.IsNullOrWhiteSpace(PostalCode)) parts.Add(PostalCode);
                if (parts.Count > 0) return string.Join(", ", parts);
                return DetailAddress;
            }
        }
    }
}
