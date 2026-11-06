// Author: Lihuan Teng (Checkout & Fulfillment Specialist) | Order Service Interface Contract` |
using System.Security.Claims;
using Popfetti.Models.ViewModels;

namespace Popfetti.Services.Interfaces
{
    public interface IOrderService
    {
        Task<MyOrdersVM> GetBuyerOrdersAsync(ClaimsPrincipal userPrincipal, string status, int page, int pageSize);
        Task<object> GetOrderTrackingAsync(long orderId);
        Task<object> ConfirmReceiptAsync(ClaimsPrincipal userPrincipal, long orderId);
        Task<object> SubmitReviewAsync(ClaimsPrincipal userPrincipal, SubmitReviewRequest request, string webRootPath);
        Task<SellerFulfillmentVM> GetSellerFulfillmentOrdersAsync(ClaimsPrincipal sellerPrincipal, string? q, string status, int page, int pageSize);
        Task<object> DispatchOrderAsync(ClaimsPrincipal sellerPrincipal, DispatchOrderRequest request);
    }
}
