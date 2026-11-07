//Author: Lihuan Teng(Checkout & Fulfillment Specialist) | Cart Service Interface Contract` 
using System.Security.Claims;
using Popfetti.Models.ViewModels;

namespace Popfetti.Services.Interfaces
{
    public interface ICartService
    {
        Task<CartSummaryDto> GetCartAsync(ClaimsPrincipal userPrincipal);
        Task<object> GetCountAsync(ClaimsPrincipal userPrincipal);
        Task<object> AddToCartAsync(ClaimsPrincipal userPrincipal, AddToCartRequest req, string returnUrl);
        Task<object> UpdateQuantityAsync(ClaimsPrincipal userPrincipal, UpdateCartQuantityRequest req);
        Task<object> RemoveItemAsync(ClaimsPrincipal userPrincipal, long cartId);
        Task<object> BatchRemoveAsync(ClaimsPrincipal userPrincipal, BatchRemoveCartItemsRequest req);
        Task<object> ClearCartAsync(ClaimsPrincipal userPrincipal);
        Task<CheckoutPreviewDto> GetCheckoutPreviewAsync(ClaimsPrincipal userPrincipal, CheckoutRequest? req, string returnUrl);
        Task<object> QuickAddAddressAsync(ClaimsPrincipal userPrincipal, AddressAndCheckoutRequest req);
        Task<object> PlaceOrderAsync(ClaimsPrincipal userPrincipal, PlaceOrderRequest req);
        Task<object> PayPendingOrderAsync(ClaimsPrincipal userPrincipal, PayPendingOrderRequest req);
        Task<object> CancelPendingOrderAsync(ClaimsPrincipal userPrincipal, CancelPendingOrderRequest req);
    }
}
