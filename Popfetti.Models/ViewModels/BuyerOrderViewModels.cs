// Author: Lihuan Teng (Checkout & Fulfillment Specialist) | Buyer Orders List, Payment Countdown, and Logistics Timeline ViewModels` |
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;

namespace Popfetti.Models.ViewModels
{
    public class MyOrdersVM
    {
        public List<BuyerOrderCardVM> Orders { get; set; } = new();
        public List<BuyerReviewedItemVM> ReviewedItems { get; set; } = new();
        public string StatusFilter { get; set; } = "All"; // All, PendingPayment, PendingShipment, Shipped, Completed, Reviewed
        public int TotalOrders { get; set; }
        public int TotalReviews { get; set; }
        public int PendingPaymentCount { get; set; }
        public int PageIndex { get; set; } = 1;
        public int PageSize { get; set; } = 5;
        public int TotalPages => PageSize > 0
            ? (int)Math.Ceiling((double)(StatusFilter == "Reviewed" ? TotalReviews : TotalOrders) / PageSize)
            : 1;
    }

    public class BuyerReviewedItemVM
    {
        public long ReviewId { get; set; }
        public long OrderId { get; set; }
        public string OrderNo { get; set; } = string.Empty;
        public long VinylId { get; set; }
        public string Title { get; set; } = string.Empty;
        public decimal Price { get; set; }
        public string? ImageUrl { get; set; }
        public int Rating { get; set; }
        public string CommentText { get; set; } = string.Empty;
        public List<string> ReviewPhotos { get; set; } = new();
        public DateTime ReviewDate { get; set; }
        public bool IsAdditionalReview => !string.IsNullOrEmpty(CommentText) && CommentText.StartsWith("[Additional Review]");
        public string CleanCommentText => IsAdditionalReview ? CommentText.Replace("[Additional Review]", "").Trim() : CommentText;
    }

    public class BuyerOrderCardVM
    {
        public long Id { get; set; }
        public string OrderNo { get; set; } = string.Empty;
        public decimal TotalAmount { get; set; }
        public decimal ShippingFee { get; set; }
        public string Status { get; set; } = string.Empty;
        public string ReceiverName { get; set; } = string.Empty;
        public string ReceiverPhone { get; set; } = string.Empty;
        public string ReceiverAddress { get; set; } = string.Empty;
        public string? Carrier { get; set; }
        public string? TrackingNumber { get; set; }
        public DateTime? PayTime { get; set; }
        public DateTime? ShipTime { get; set; }
        public DateTime? CompleteTime { get; set; }
        public DateTime CreatedAt { get; set; }

        public List<BuyerOrderItemVM> Items { get; set; } = new();

        public bool CanTrack => Status == "Shipped" || Status == "Completed";
        public bool CanConfirmReceipt => Status == "Shipped";
        public bool CanReview => Status == "Completed";
        public bool IsPendingPayment => Status == "PendingPayment";
        public int RemainingSeconds => Math.Max(0, (int)Math.Ceiling((CreatedAt.AddMinutes(1) - DateTime.UtcNow).TotalSeconds));
        public bool IsExpired => Status == "PendingPayment" && RemainingSeconds <= 0;
        public TimeSpan TimeRemaining => CreatedAt.AddMinutes(1) > DateTime.UtcNow ? (CreatedAt.AddMinutes(1) - DateTime.UtcNow) : TimeSpan.Zero;
        public string CreatedAtUtcIso => DateTime.SpecifyKind(CreatedAt, DateTimeKind.Utc).ToString("yyyy-MM-ddTHH:mm:ssZ");
        public decimal ItemsSubtotal => Math.Max(0m, TotalAmount - ShippingFee);
        public bool CanPay => Status == "PendingPayment" && !IsExpired;
        public bool CanCancel => Status == "PendingPayment";
    }



    public class BuyerOrderItemVM
    {
        public long Id { get; set; }
        public long VinylId { get; set; }
        public string Title { get; set; } = string.Empty;
        public decimal Price { get; set; }
        public int Quantity { get; set; }
        public decimal Subtotal { get; set; }
        public string? ImageUrl { get; set; }
        public bool HasReviewed { get; set; }
    }

    public class LogisticsTimelineVM
    {
        public long OrderId { get; set; }
        public string OrderNo { get; set; } = string.Empty;
        public string Carrier { get; set; } = string.Empty;
        public string TrackingNumber { get; set; } = string.Empty;
        public string OfficialTrackingUrl { get; set; } = string.Empty;
        public string OriginLocation { get; set; } = "London, UK";
        public string DestinationCity { get; set; } = string.Empty;
        public string DestinationPostalCode { get; set; } = string.Empty;
        public string RecipientName { get; set; } = string.Empty;
        public string? Status { get; set; }
        public DateTime? ShippedAt { get; set; }
        public DateTime? CompletedAt { get; set; }

        public List<TimelineNodeVM> Nodes { get; set; } = new();
    }

    public class TimelineNodeVM
    {
        public int StepIndex { get; set; }
        public string Title { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public string FormattedTime { get; set; } = string.Empty;
        public bool IsReached { get; set; }
        public bool IsCurrentActive { get; set; }
        public bool IsFutureEstimated { get; set; }
    }

    public class SubmitReviewRequest
    {
        [Required]
        public long OrderId { get; set; }

        [Required]
        public long VinylId { get; set; }

        [Range(1, 5, ErrorMessage = "Please select a rating between 1 and 5 stars.")]
        public int Rating { get; set; } = 5;

        [Required(ErrorMessage = "Please write your listening impression.")]
        [MaxLength(1000, ErrorMessage = "Review cannot exceed 1000 characters.")]
        public string CommentText { get; set; } = string.Empty;

        public string? ImageUrls { get; set; } // JSON or comma-separated URLs

        public List<IFormFile>? PhotoFiles { get; set; }
    }
}
