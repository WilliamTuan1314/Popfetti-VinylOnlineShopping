using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Popfetti.DataAccess.Data;
using Popfetti.Models;
using Popfetti.Models.ViewModels;
using Popfetti.Utility;

namespace Popfetti.web.Controllers
{
    public class CartController : Controller
    {
        private readonly ApplicationDbContext _db;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly ILogger<CartController> _logger;

        public CartController(
            ApplicationDbContext db,
            UserManager<ApplicationUser> userManager,
            ILogger<CartController> logger)
        {
            _db = db;
            _userManager = userManager;
            _logger = logger;
        }

        // =========================================================================
        // 1. GET CART (Scoped strictly to current authenticated user)
        // =========================================================================
        [HttpGet]
        public async Task<IActionResult> GetCart()
        {
            if (!User.Identity?.IsAuthenticated ?? true)
            {
                return Json(new CartSummaryDto
                {
                    Success = true,
                    IsAuth = false,
                    TotalCount = 0,
                    Subtotal = 0m,
                    FormattedSubtotal = "£0.00",
                    Items = new List<CartItemDto>(),
                    Message = "Guest user"
                });
            }

            var user = await _userManager.GetUserAsync(User);
            if (user == null)
            {
                return Json(new CartSummaryDto
                {
                    Success = true,
                    IsAuth = false,
                    TotalCount = 0,
                    Subtotal = 0m,
                    FormattedSubtotal = "£0.00",
                    Items = new List<CartItemDto>()
                });
            }

            var cartItems = await _db.ShoppingCarts
                .Include(c => c.Vinyl)
                    .ThenInclude(v => v!.Seller)
                .Where(c => c.ApplicationUserId == user.Id)
                .OrderByDescending(c => c.CreatedAt)
                .ToListAsync();

            var dtoList = cartItems.Where(c => c.Vinyl != null).Select(c => new CartItemDto
            {
                CartId = c.Id,
                VinylId = c.VinylId,
                Title = c.Vinyl!.Title,
                Price = c.Vinyl.Price,
                FormattedPrice = $"£{c.Vinyl.Price:0.00}",
                ImageUrl = string.IsNullOrEmpty(c.Vinyl.CoverImage) ? "/images/popfetti-logo.png" : c.Vinyl.CoverImage,
                Count = c.Count,
                Stock = c.Vinyl.Stock,
                Subtotal = c.Vinyl.Price * c.Count,
                FormattedSubtotal = $"£{(c.Vinyl.Price * c.Count):0.00}",
                SellerId = c.Vinyl.SellerId,
                SellerName = !string.IsNullOrWhiteSpace(c.Vinyl.Seller?.ShopName) ? c.Vinyl.Seller.ShopName : (!string.IsNullOrWhiteSpace(c.Vinyl.Seller?.FullName) ? c.Vinyl.Seller.FullName : (c.Vinyl.Seller?.UserName ?? "Mondo Vinyl Vault")),
                OriginLocation = string.IsNullOrEmpty(c.Vinyl.OriginLocation) ? "London, UK" : c.Vinyl.OriginLocation
            }).ToList();

            int totalCount = dtoList.Sum(i => i.Count);
            decimal subtotal = dtoList.Sum(i => i.Subtotal);

            return Json(new CartSummaryDto
            {
                Success = true,
                IsAuth = true,
                TotalCount = totalCount,
                Subtotal = subtotal,
                FormattedSubtotal = $"£{subtotal:0.00}",
                Items = dtoList
            });
        }

        // Quick badge count
        [HttpGet]
        public async Task<IActionResult> GetCount()
        {
            if (!User.Identity?.IsAuthenticated ?? true)
            {
                return Json(new { count = 0, isAuth = false });
            }

            var user = await _userManager.GetUserAsync(User);
            if (user == null)
            {
                return Json(new { count = 0, isAuth = false });
            }

            int count = await _db.ShoppingCarts
                .Where(c => c.ApplicationUserId == user.Id)
                .SumAsync(c => (int?)c.Count) ?? 0;

            return Json(new { count = count, isAuth = true });
        }

        // =========================================================================
        // 2. ADD TO CART (User isolation + Stock Check + Guest Interception)
        // =========================================================================
        [HttpPost]
        public async Task<IActionResult> AddToCart([FromBody] AddToCartRequest req)
        {
            if (!User.Identity?.IsAuthenticated ?? true)
            {
                string returnUrl = Request.Headers["Referer"].ToString();
                if (string.IsNullOrWhiteSpace(returnUrl)) returnUrl = "/";
                return Json(new
                {
                    success = false,
                    isAuth = false,
                    message = "Please sign in to add pressings to your record crate.",
                    loginUrl = Url.Action("Login", "Account", new { returnUrl = returnUrl })
                });
            }

            var user = await _userManager.GetUserAsync(User);
            if (user == null)
            {
                return Json(new { success = false, isAuth = false, message = "Session expired. Please sign in again." });
            }

            if (req.Count <= 0) req.Count = 1;

            var vinyl = await _db.MusicVinyls.FirstOrDefaultAsync(v => v.Id == req.VinylId);
            if (vinyl == null || vinyl.Status != SD.Status_Active || vinyl.AuditStatus != SD.Audit_Approved)
            {
                return Json(new { success = false, message = "This vinyl pressing is not currently available for purchase." });
            }

            if (vinyl.Stock <= 0)
            {
                return Json(new { success = false, message = "Sorry, this pressing is currently sold out." });
            }

            // Find existing record strictly for this user
            var existing = await _db.ShoppingCarts
                .FirstOrDefaultAsync(c => c.ApplicationUserId == user.Id && c.VinylId == req.VinylId);

            int targetCount = req.Count;
            if (existing != null)
            {
                targetCount = existing.Count + req.Count;
            }

            if (targetCount > vinyl.Stock)
            {
                return Json(new
                {
                    success = false,
                    message = $"Cannot add more copies. Available stock is {vinyl.Stock} (you have {existing?.Count ?? 0} in crate)."
                });
            }

            if (existing != null)
            {
                existing.Count = targetCount;
            }
            else
            {
                _db.ShoppingCarts.Add(new ShoppingCart
                {
                    ApplicationUserId = user.Id,
                    VinylId = req.VinylId,
                    Count = req.Count,
                    CreatedAt = DateTime.UtcNow
                });
            }

            await _db.SaveChangesAsync();

            _logger.LogInformation("User {UserId} added vinyl #{VinylId} to crate (qty: {Qty})", user.Id, req.VinylId, req.Count);

            return await GetCart();
        }

        // =========================================================================
        // 3. UPDATE QUANTITY (+ / - / set)
        // =========================================================================
        [HttpPost]
        public async Task<IActionResult> UpdateQuantity([FromBody] UpdateCartQuantityRequest req)
        {
            if (!User.Identity?.IsAuthenticated ?? true)
            {
                return Json(new { success = false, isAuth = false, message = "Please sign in first." });
            }

            var user = await _userManager.GetUserAsync(User);
            if (user == null) return Challenge();

            var cartItem = await _db.ShoppingCarts
                .Include(c => c.Vinyl)
                .FirstOrDefaultAsync(c => c.Id == req.CartId && c.ApplicationUserId == user.Id);

            if (cartItem == null)
            {
                return Json(new { success = false, message = "Item not found in your crate." });
            }

            int newCount = cartItem.Count;
            if (req.Delta.HasValue)
            {
                newCount += req.Delta.Value;
            }
            else if (req.Count.HasValue)
            {
                newCount = req.Count.Value;
            }

            if (newCount <= 0)
            {
                _db.ShoppingCarts.Remove(cartItem);
                await _db.SaveChangesAsync();
                return await GetCart();
            }

            if (cartItem.Vinyl != null && newCount > cartItem.Vinyl.Stock)
            {
                return Json(new
                {
                    success = false,
                    message = $"Only {cartItem.Vinyl.Stock} copies available in stock."
                });
            }

            cartItem.Count = newCount;
            await _db.SaveChangesAsync();

            return await GetCart();
        }

        // =========================================================================
        // 4. REMOVE ITEM
        // =========================================================================
        [HttpPost]
        public async Task<IActionResult> RemoveItem([FromBody] RemoveCartItemRequest req)
        {
            if (!User.Identity?.IsAuthenticated ?? true)
            {
                return Json(new { success = false, isAuth = false });
            }

            var user = await _userManager.GetUserAsync(User);
            if (user == null) return Challenge();

            var cartItem = await _db.ShoppingCarts
                .FirstOrDefaultAsync(c => c.Id == req.CartId && c.ApplicationUserId == user.Id);

            if (cartItem != null)
            {
                _db.ShoppingCarts.Remove(cartItem);
                await _db.SaveChangesAsync();
            }

            return await GetCart();
        }

        // Batch remove selected items
        [HttpPost]
        public async Task<IActionResult> BatchRemove([FromBody] BatchRemoveCartItemsRequest req)
        {
            if (!User.Identity?.IsAuthenticated ?? true)
            {
                return Json(new { success = false, isAuth = false });
            }

            var user = await _userManager.GetUserAsync(User);
            if (user == null) return Challenge();

            if (req?.CartIds != null && req.CartIds.Any())
            {
                var items = await _db.ShoppingCarts
                    .Where(c => c.ApplicationUserId == user.Id && req.CartIds.Contains(c.Id))
                    .ToListAsync();

                if (items.Any())
                {
                    _db.ShoppingCarts.RemoveRange(items);
                    await _db.SaveChangesAsync();
                }
            }

            return await GetCart();
        }

        // =========================================================================
        // 5. CLEAR CART
        // =========================================================================
        [HttpPost]
        public async Task<IActionResult> ClearCart()
        {
            if (!User.Identity?.IsAuthenticated ?? true)
            {
                return Json(new { success = false, isAuth = false });
            }

            var user = await _userManager.GetUserAsync(User);
            if (user == null) return Challenge();

            var items = await _db.ShoppingCarts
                .Where(c => c.ApplicationUserId == user.Id)
                .ToListAsync();

            if (items.Any())
            {
                _db.ShoppingCarts.RemoveRange(items);
                await _db.SaveChangesAsync();
            }

            return await GetCart();
        }

        // =========================================================================
        // 6. CHECKOUT: ADDRESS CHECK & DIRECT PAYMENT FLOW (Supports item selection)
        // =========================================================================
        [HttpPost]
        public async Task<IActionResult> Checkout([FromBody] CheckoutRequest? req)
        {
            if (!User.Identity?.IsAuthenticated ?? true)
            {
                string returnUrl = Request.Headers["Referer"].ToString();
                if (string.IsNullOrWhiteSpace(returnUrl)) returnUrl = "/";
                return Json(new
                {
                    success = false,
                    isAuth = false,
                    message = "Please sign in to proceed to checkout.",
                    loginUrl = Url.Action("Login", "Account", new { returnUrl = returnUrl })
                });
            }

            var user = await _userManager.GetUserAsync(User);
            if (user == null) return Challenge();

            // 1. Check if cart is empty or filter by user selected items
            var cartQuery = _db.ShoppingCarts
                .Include(c => c.Vinyl)
                .Where(c => c.ApplicationUserId == user.Id);

            if (req?.SelectedCartIds != null && req.SelectedCartIds.Any())
            {
                cartQuery = cartQuery.Where(c => req.SelectedCartIds.Contains(c.Id));
            }

            var cartItems = await cartQuery.ToListAsync();

            if (!cartItems.Any())
            {
                return Json(new { success = false, message = "Please select at least one vinyl pressing from your crate to proceed." });
            }

            // 2. Check address presence in UserAddresses
            var addresses = await _db.UserAddresses
                .Where(a => a.UserId == user.Id && !a.IsDeleted)
                .OrderByDescending(a => a.IsDefault)
                .ThenByDescending(a => a.CreatedAt)
                .ToListAsync();

            if (!addresses.Any())
            {
                // Branch A: No shipping address, prompt Add Address Modal
                return Json(new
                {
                    success = false,
                    needsAddress = true,
                    message = "Please add a shipping address before completing your payment."
                });
            }

            // Branch B: Address exists, take default address and execute immediate payment
            var defaultAddress = addresses.FirstOrDefault(a => a.IsDefault) ?? addresses.First();
            return await ExecutePaymentAndOrderCreation(user, defaultAddress, cartItems);
        }

        // Branch A Save Address & Complete Payment in one atomic flow
        [HttpPost]
        public async Task<IActionResult> SaveAddressAndCheckout([FromBody] AddressAndCheckoutRequest req)
        {
            if (!User.Identity?.IsAuthenticated ?? true)
            {
                return Json(new { success = false, isAuth = false, message = "Session expired. Please sign in." });
            }

            var user = await _userManager.GetUserAsync(User);
            if (user == null) return Challenge();

            if (!ModelState.IsValid)
            {
                var errors = string.Join("; ", ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage));
                return Json(new { success = false, message = errors });
            }

            var cartQuery = _db.ShoppingCarts
                .Include(c => c.Vinyl)
                .Where(c => c.ApplicationUserId == user.Id);

            if (req.SelectedCartIds != null && req.SelectedCartIds.Any())
            {
                cartQuery = cartQuery.Where(c => req.SelectedCartIds.Contains(c.Id));
            }

            var cartItems = await cartQuery.ToListAsync();

            if (!cartItems.Any())
            {
                return Json(new { success = false, message = "Please select at least one vinyl pressing from your crate to proceed." });
            }

            using var transaction = await _db.Database.BeginTransactionAsync();
            try
            {
                // Set all other addresses to non-default
                var existingAddresses = await _db.UserAddresses
                    .Where(a => a.UserId == user.Id && !a.IsDeleted)
                    .ToListAsync();

                foreach (var a in existingAddresses)
                {
                    a.IsDefault = false;
                }

                // Add new default address
                var newAddress = new UserAddress
                {
                    UserId = user.Id,
                    RecipientName = req.RecipientName.Trim(),
                    Phone = req.Phone.Trim(),
                    AddressLine1 = req.AddressLine1.Trim(),
                    AddressLine2 = req.AddressLine2?.Trim(),
                    City = req.City.Trim(),
                    PostalCode = req.PostalCode.Trim().ToUpperInvariant(),
                    IsDefault = true,
                    IsDeleted = false,
                    CreatedAt = DateTime.UtcNow
                };

                _db.UserAddresses.Add(newAddress);
                await _db.SaveChangesAsync();

                // Complete Order Creation
                var result = await ExecutePaymentCore(user, newAddress, cartItems);
                await transaction.CommitAsync();

                return Json(result);
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                _logger.LogError(ex, "Checkout transaction failed for user {UserId}", user.Id);
                return Json(new { success = false, message = ex.Message });
            }
        }

        // =========================================================================
        // PRIVATE HELPER: ORDER CREATION, STOCK DEDUCTION & SPLIT BY SELLER
        // =========================================================================
        private async Task<IActionResult> ExecutePaymentAndOrderCreation(
            ApplicationUser user,
            UserAddress address,
            List<ShoppingCart> cartItems)
        {
            using var transaction = await _db.Database.BeginTransactionAsync();
            try
            {
                var result = await ExecutePaymentCore(user, address, cartItems);
                await transaction.CommitAsync();
                return Json(result);
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                _logger.LogError(ex, "Payment execution failed for user {UserId}", user.Id);
                return Json(new { success = false, message = ex.Message });
            }
        }

        private async Task<object> ExecutePaymentCore(
            ApplicationUser user,
            UserAddress address,
            List<ShoppingCart> cartItems)
        {
            // 1. Verify and deduct stock for all items
            foreach (var item in cartItems)
            {
                var vinyl = await _db.MusicVinyls.FirstOrDefaultAsync(v => v.Id == item.VinylId);
                if (vinyl == null)
                {
                    throw new Exception("One of the vinyl pressings in your crate is no longer available.");
                }
                if (vinyl.Stock < item.Count)
                {
                    throw new Exception($"Pressing '{vinyl.Title}' only has {vinyl.Stock} copies left. Please adjust your crate.");
                }

                vinyl.Stock -= item.Count;
            }

            // Fallback default seller if vinyl has no seller
            var defaultSeller = await _db.Users.FirstOrDefaultAsync(u => u.Email == "seller@popfetti.com") ?? user;

            // 2. Group items by Seller (automatic routing and order splitting per seller)
            var sellerGroups = cartItems.GroupBy(c => !string.IsNullOrEmpty(c.Vinyl?.SellerId) ? c.Vinyl.SellerId : defaultSeller.Id);

            var createdOrderNumbers = new List<string>();
            var createdOrderIds = new List<long>();
            decimal grandTotal = 0m;
            string formattedAddress = $"{address.AddressLine1}{(string.IsNullOrEmpty(address.AddressLine2) ? "" : ", " + address.AddressLine2)}, {address.City}, {address.PostalCode}";

            foreach (var group in sellerGroups)
            {
                string sellerId = group.Key;
                string orderNo = $"ORD-{DateTime.UtcNow:yyyyMMdd}-{Random.Shared.Next(10000, 99999)}";
                decimal groupTotal = group.Sum(i => i.Vinyl!.Price * i.Count);
                grandTotal += groupTotal;

                var order = new Orders
                {
                    OrderNo = orderNo,
                    BuyerId = user.Id,
                    SellerId = sellerId,
                    TotalAmount = groupTotal,
                    ShippingFee = 0.00m,
                    Status = SD.Order_PendingShipment, // Awaiting Shipment
                    ReceiverName = address.RecipientName,
                    ReceiverPhone = address.Phone,
                    ReceiverAddress = formattedAddress,
                    PayTime = DateTime.UtcNow,
                    CreatedAt = DateTime.UtcNow
                };

                _db.Orders.Add(order);
                await _db.SaveChangesAsync();

                createdOrderIds.Add(order.Id);

                foreach (var item in group)
                {
                    var orderItem = new OrderItem
                    {
                        OrderId = order.Id,
                        VinylId = item.VinylId,
                        SellerId = sellerId,
                        TitleSnapshot = item.Vinyl!.Title,
                        PriceSnapshot = item.Vinyl.Price,
                        ImageSnapshot = item.Vinyl.CoverImage,
                        Quantity = item.Count,
                        Subtotal = item.Vinyl.Price * item.Count
                    };
                    _db.OrderItems.Add(orderItem);
                }

                createdOrderNumbers.Add(orderNo);
            }

            // 3. Clear user's purchased items from shopping cart
            _db.ShoppingCarts.RemoveRange(cartItems);
            await _db.SaveChangesAsync();

            _logger.LogInformation("Checkout completed for Buyer {BuyerId}. Orders created: {Orders}, Total: £{Total:0.00}",
                user.Id, string.Join(", ", createdOrderNumbers), grandTotal);

            return new
            {
                success = true,
                message = "Payment Successful!",
                totalPaid = $"£{grandTotal:0.00}",
                orderId = createdOrderIds.FirstOrDefault(),
                orderIds = createdOrderIds,
                orderNumbers = createdOrderNumbers,
                orderCount = createdOrderNumbers.Count,
                myOrdersUrl = Url.Action("MyOrders", "Account")
            };
        }
    }
}
