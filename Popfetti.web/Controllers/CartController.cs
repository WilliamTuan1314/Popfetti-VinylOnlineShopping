// Author: Lihuan Teng (Checkout & Fulfillment Specialist) | Thin Controller for Cart Operations, Zero-Trust Checkout & Payment Lifecycle
using Microsoft.AspNetCore.Mvc;
using Popfetti.Models.ViewModels;
using Popfetti.Services.Interfaces;

namespace Popfetti.web.Controllers
{
    /// <summary>
    /// Thin Controller for Cart & Checkout.
    /// Delegates all business operations, inventory checks, transactions, and Royal Mail logistics setup
    /// to <see cref="ICartService"/>.
    /// </summary>
    public class CartController : Controller
    {
        private readonly ICartService _cartService;

        public CartController(ICartService cartService)
        {
            _cartService = cartService;
        }


        // 1. Get current user's crate
        [HttpGet]
        public async Task<IActionResult> GetCart()
        {
            var result = await _cartService.GetCartAsync(User);
            return Json(result);
        }

        // 2. Cart badge count
        [HttpGet]
        public async Task<IActionResult> GetCount()
        {
            var result = await _cartService.GetCountAsync(User);
            return Json(result);
        }

        // 3. Add vinyl pressing to crate
        [HttpPost]
        public async Task<IActionResult> AddToCart([FromBody] AddToCartRequest req)
        {
            string returnUrl = Request.Headers["Referer"].ToString();
            if (string.IsNullOrWhiteSpace(returnUrl))
            {
                returnUrl = Url.Action("Details", "Home", new { id = req.VinylId }) ?? "/";
            }
            var result = await _cartService.AddToCartAsync(User, req, returnUrl);
            return Json(result);
        }

        // 4. Update item quantity (+ / -)
        [HttpPost]
        public async Task<IActionResult> UpdateQuantity([FromBody] UpdateCartQuantityRequest req)
        {
            var result = await _cartService.UpdateQuantityAsync(User, req);
            return Json(result);
        }

        // 5. Remove single item
        [HttpPost]
        public async Task<IActionResult> RemoveItem([FromBody] RemoveCartItemRequest req)
        {
            var result = await _cartService.RemoveItemAsync(User, req.CartId);
            return Json(result);
        }

        // 6. Batch remove items
        [HttpPost]
        public async Task<IActionResult> BatchRemove([FromBody] BatchRemoveCartItemsRequest req)
        {
            var result = await _cartService.BatchRemoveAsync(User, req);
            return Json(result);
        }

        // 7. Clear all items
        [HttpPost]
        public async Task<IActionResult> ClearCart()
        {
            var result = await _cartService.ClearCartAsync(User);
            return Json(result);
        }

        // 8. Checkout preview (address list, stock validation, courier fee)
        [HttpPost]
        public async Task<IActionResult> GetCheckoutPreview([FromBody] CheckoutRequest? req)
        {
            string returnUrl = Request.Headers["Referer"].ToString();
            if (string.IsNullOrWhiteSpace(returnUrl)) returnUrl = "/";
            var result = await _cartService.GetCheckoutPreviewAsync(User, req, returnUrl);
            return Json(result);
        }

        // 9. Quick add address inside checkout modal
        [HttpPost]
        public async Task<IActionResult> QuickAddAddress([FromBody] AddressAndCheckoutRequest req)
        {
            var result = await _cartService.QuickAddAddressAsync(User, req);
            return Json(result);
        }

        // 10. Place order (Pay now -> PendingShipment, Pay later -> PendingPayment with 1-min countdown)
        [HttpPost]
        public async Task<IActionResult> PlaceOrder([FromBody] PlaceOrderRequest req)
        {
            var result = await _cartService.PlaceOrderAsync(User, req);
            return Json(result);
        }

        // 11. Pay pending order (1-min timeout check & inventory state validation)
        [HttpPost]
        public async Task<IActionResult> PayPendingOrder([FromBody] PayPendingOrderRequest req)
        {
            var result = await _cartService.PayPendingOrderAsync(User, req);
            return Json(result);
        }

        // 12. Cancel pending order & release held inventory
        [HttpPost]
        public async Task<IActionResult> CancelPendingOrder([FromBody] CancelPendingOrderRequest req)
        {
            var result = await _cartService.CancelPendingOrderAsync(User, req);
            return Json(result);
        }

        // Legacy compatibility routes
        [HttpPost]
        public async Task<IActionResult> Checkout([FromBody] CheckoutRequest? req)
        {
            return await GetCheckoutPreview(req);
        }

        [HttpPost]
        public async Task<IActionResult> SaveAddressAndCheckout([FromBody] AddressAndCheckoutRequest req)
        {
            return await QuickAddAddress(req);
        }
    }
}
