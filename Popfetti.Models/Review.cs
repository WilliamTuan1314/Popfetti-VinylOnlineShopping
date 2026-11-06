// Author: Lihuan Teng (Checkout & Fulfillment Specialist) | Acoustic Review Entity with Verified Receipt Ownership Enforcement` |
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Popfetti.Models
{
    public class Review
    {
        [Key]
        public long Id { get; set; }

        [Required]
        public long OrderId { get; set; }

        [ForeignKey("OrderId")]
        public virtual Orders? Order { get; set; }

        [Required]
        public long VinylId { get; set; }

        [ForeignKey("VinylId")]
        public virtual MusicVinyl? Vinyl { get; set; }

        [Required]
        public string UserId { get; set; } = null!;

        [ForeignKey("UserId")]
        public virtual ApplicationUser? User { get; set; }

        [Required]
        [Range(1, 5, ErrorMessage = "Rating must be between 1 and 5")]
        public int Rating { get; set; } = 5;

        [Required]
        [MaxLength(1000)]
        public string CommentText { get; set; } = string.Empty;

        public string? ImageUrls { get; set; } // JSON array of unboxing photo URLs

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}
