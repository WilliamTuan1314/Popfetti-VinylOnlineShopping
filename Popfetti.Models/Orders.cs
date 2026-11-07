// Author: lihuan Teng (Checkout & Fulfillment Specialist) | Orders Master Entity (BuyerId, Payment Status, Royal Mail Tracking Number)` |
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Popfetti.Models
{
    public class Orders
    {
        [Key]
        public long Id { get; set; }

        [Required]
        [MaxLength(50)]
        public string OrderNo { get; set; } = string.Empty;

        [Required]
        public string BuyerId { get; set; } = null!;

        [ForeignKey("BuyerId")]
        public virtual ApplicationUser? Buyer { get; set; }

        [MaxLength(450)]
        public string? SellerId { get; set; }

        [ForeignKey("SellerId")]
        public virtual ApplicationUser? Seller { get; set; }

        [Required]
        [Column(TypeName = "decimal(18,2)")]
        public decimal TotalAmount { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal ShippingFee { get; set; } = 0.00m;

        [Required]
        [MaxLength(30)]
        public string Status { get; set; } = "PendingPayment"; // PendingPayment, PendingShipment, Shipped, Completed, Closed

        [Required]
        [MaxLength(50)]
        public string ReceiverName { get; set; } = string.Empty;

        [Required]
        [MaxLength(30)]
        public string ReceiverPhone { get; set; } = string.Empty;

        [Required]
        [MaxLength(300)]
        public string ReceiverAddress { get; set; } = string.Empty;

        [MaxLength(50)]
        public string? Carrier { get; set; }

        [MaxLength(100)]
        public string? TrackingNumber { get; set; }

        public DateTime? PayTime { get; set; }

        public DateTime? ShipTime { get; set; }

        public DateTime? CompleteTime { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public virtual ICollection<OrderItem> OrderItems { get; set; } = new List<OrderItem>();
    }
}
