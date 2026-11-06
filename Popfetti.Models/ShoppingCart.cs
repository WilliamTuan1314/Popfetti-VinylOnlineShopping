// Author: Lihuan Teng (Checkout & Fulfillment Specialist) | Shopping Cart Entity with Composite Unique Index [ApplicationUserId, VinylId]` |
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Popfetti.Models
{
    public class ShoppingCart
    {
        [Key]
        public long Id { get; set; }

        [Required]
        public long VinylId { get; set; }

        [ForeignKey("VinylId")]
        public virtual MusicVinyl? Vinyl { get; set; }

        [Required]
        public string ApplicationUserId { get; set; } = null!;

        [ForeignKey("ApplicationUserId")]
        public virtual ApplicationUser? ApplicationUser { get; set; }

        [Range(1, 100, ErrorMessage = "Please enter a value between 1 and 100")]
        public int Count { get; set; } = 1;

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        [NotMapped]
        public decimal Price { get; set; }
    }
}
