// Author: Lihuan Teng (Checkout & Fulfillment Specialist) | Cart Item, Summary DTO, and Checkout Preview ViewModels` |
using System.ComponentModel.DataAnnotations;

namespace Popfetti.Models.ViewModels
{
    public class AddToCartRequest
    {
        [Required]
        public long VinylId { get; set; }

        [Range(1, 100)]
        public int Count { get; set; } = 1;
    }

    public class UpdateCartQuantityRequest
    {
        [Required]
        public long CartId { get; set; }

        public int? Delta { get; set; }

        public int? Count { get; set; }
    }

    public class RemoveCartItemRequest
    {
        [Required]
        public long CartId { get; set; }
    }

    public class BatchRemoveCartItemsRequest
    {
        public List<long> CartIds { get; set; } = new();
    }

    public class CheckoutRequest
    {
        public List<long>? SelectedCartIds { get; set; }
    }

    public class AddressAndCheckoutRequest
    {
        [Required(ErrorMessage = "Recipient name is required.")]
        [MaxLength(50)]
        public string RecipientName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Phone number is required.")]
        [MaxLength(30)]
        public string Phone { get; set; } = string.Empty;

        [Required(ErrorMessage = "Address is required.")]
        [MaxLength(200)]
        public string AddressLine1 { get; set; } = string.Empty;

        [MaxLength(200)]
        public string? AddressLine2 { get; set; }

        [Required(ErrorMessage = "City is required.")]
        [MaxLength(100)]
        public string City { get; set; } = string.Empty;

        [Required(ErrorMessage = "Postal code is required.")]
        [MaxLength(20)]
        public string PostalCode { get; set; } = string.Empty;

        public List<long>? SelectedCartIds { get; set; }
    }

    public class CartItemDto
    {
        public long CartId { get; set; }
        public long VinylId { get; set; }
        public string Title { get; set; } = string.Empty;
        public decimal Price { get; set; }
        public string FormattedPrice { get; set; } = string.Empty;
        public string ImageUrl { get; set; } = string.Empty;
        public int Count { get; set; }
        public int Stock { get; set; }
        public decimal Subtotal { get; set; }
        public string FormattedSubtotal { get; set; } = string.Empty;
        public string SellerId { get; set; } = string.Empty;
        public string SellerName { get; set; } = string.Empty;
        public string OriginLocation { get; set; } = string.Empty;
    }

    public class CartSummaryDto
    {
        public bool Success { get; set; } = true;
        public bool IsAuth { get; set; } = true;
        public int TotalCount { get; set; }
        public decimal Subtotal { get; set; }
        public string FormattedSubtotal { get; set; } = string.Empty;
        public List<CartItemDto> Items { get; set; } = new();
        public string? Message { get; set; }
    }

    public class AddressSummaryDto
    {
        public long Id { get; set; }
        public string RecipientName { get; set; } = string.Empty;
        public string Phone { get; set; } = string.Empty;
        public string AddressLine1 { get; set; } = string.Empty;
        public string? AddressLine2 { get; set; }
        public string City { get; set; } = string.Empty;
        public string PostalCode { get; set; } = string.Empty;
        public string FormattedAddress { get; set; } = string.Empty;
        public bool IsDefault { get; set; }
    }

    public class CheckoutPreviewDto
    {
        public bool Success { get; set; } = true;
        public bool IsAuth { get; set; } = true;
        public string? Message { get; set; }
        public bool HasAddress { get; set; }
        public long? SelectedAddressId { get; set; }
        public List<AddressSummaryDto> Addresses { get; set; } = new();
        public List<CartItemDto> Items { get; set; } = new();
        public decimal Subtotal { get; set; }
        public string FormattedSubtotal { get; set; } = string.Empty;
        public decimal ShippingFee { get; set; }
        public string FormattedShippingFee { get; set; } = string.Empty;
        public decimal TotalAmount { get; set; }
        public string FormattedTotalAmount { get; set; } = string.Empty;
    }

    public class PlaceOrderRequest
    {
        public List<long>? SelectedCartIds { get; set; }
        public long AddressId { get; set; }
        public decimal ShippingFee { get; set; }
        public bool PayNow { get; set; } // true: direct payment (PendingShipment); false: cancel/pay later (PendingPayment)
    }

    public class PayPendingOrderRequest
    {
        [Required]
        public long OrderId { get; set; }
    }

    public class CancelPendingOrderRequest
    {
        [Required]
        public long OrderId { get; set; }
    }
}

