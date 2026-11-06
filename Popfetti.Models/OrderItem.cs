// Author: Lihuan Teng (Checkout & Fulfillment Specialist) | OrderItem Detail Entity with Multi-Seller Scoping (SellerId Foreign Key)` |
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Popfetti.Models
{
    public class OrderItem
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
        public string SellerId { get; set; } = null!;

        [ForeignKey("SellerId")]
        public virtual ApplicationUser? Seller { get; set; }

        [Required]
        [MaxLength(200)]
        public string TitleSnapshot { get; set; } = string.Empty;

        [Required]
        [Column(TypeName = "decimal(18,2)")]
        public decimal PriceSnapshot { get; set; }

        [MaxLength(500)]
        public string? ImageSnapshot { get; set; }

        [Required]
        [Range(1, 10000)]
        public int Quantity { get; set; } = 1;

        [Required]
        [Column(TypeName = "decimal(18,2)")]
        public decimal Subtotal { get; set; }
    }
}
