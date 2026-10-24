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
        // =========================================================================
        // 6. CHECKOUT PREVIEW: Address check, Cart items, Random Shipping Fee & Totals
        // =========================================================================
        [HttpPost]
        public async Task<IActionResult> GetCheckoutPreview([FromBody] CheckoutRequest? req)
        {
            if (!User.Identity?.IsAuthenticated ?? true)
            {
                string returnUrl = Request.Headers["Referer"].ToString();
                if (string.IsNullOrWhiteSpace(returnUrl)) returnUrl = "/";
                return Json(new CheckoutPreviewDto
                {
                    Success = false,
                    IsAuth = false,
                    Message = "Please sign in to proceed to checkout."
                });
            }

            var user = await _userManager.GetUserAsync(User);
            if (user == null)
            {
                return Json(new CheckoutPreviewDto
                {
                    Success = false,
                    IsAuth = false,
                    Message = "User session expired."
                });
            }

            // 1. Fetch selected cart items
            var cartQuery = _db.ShoppingCarts
                .Include(c => c.Vinyl)
                    .ThenInclude(v => v!.Seller)
                .Where(c => c.ApplicationUserId == user.Id);

            if (req?.SelectedCartIds != null && req.SelectedCartIds.Any())
            {
                cartQuery = cartQuery.Where(c => req.SelectedCartIds.Contains(c.Id));
            }

            var cartItems = await cartQuery.ToListAsync();
            if (!cartItems.Any())
            {
                return Json(new CheckoutPreviewDto
                {
                    Success = false,
                    Message = "Please select at least one vinyl pressing from your crate to proceed."
                });
            }

            // 2. Stock and availability check
            foreach (var item in cartItems)
            {
                if (item.Vinyl == null || item.Vinyl.Status != SD.Status_Active || item.Vinyl.AuditStatus != SD.Audit_Approved)
                {
                    return Json(new CheckoutPreviewDto
                    {
                        Success = false,
                        Message = $"Pressing '{item.Vinyl?.Title ?? "Unknown"}' is no longer active in our catalog."
                    });
                }
                if (item.Vinyl.Stock < item.Count)
                {
                    return Json(new CheckoutPreviewDto
                    {
                        Success = false,
                        Message = $"Pressing '{item.Vinyl.Title}' only has {item.Vinyl.Stock} copies left. Please adjust your crate."
                    });
                }
            }

            var itemDtos = cartItems.Select(c => new CartItemDto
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

            decimal subtotal = itemDtos.Sum(i => i.Subtotal);

            // 3. User addresses
            var addresses = await _db.UserAddresses
                .Where(a => a.UserId == user.Id && !a.IsDeleted)
                .OrderByDescending(a => a.IsDefault)
                .ThenByDescending(a => a.CreatedAt)
                .ToListAsync();

            var addressDtos = addresses.Select(a => new AddressSummaryDto
            {
                Id = a.Id,
                RecipientName = a.DisplayRecipient,
                Phone = a.Phone,
                AddressLine1 = a.AddressLine1 ?? "",
                AddressLine2 = a.AddressLine2,
                City = a.City ?? "",
                PostalCode = a.PostalCode ?? "",
                FormattedAddress = a.FormattedAddress,
                IsDefault = a.IsDefault
            }).ToList();

            var defaultAddress = addressDtos.FirstOrDefault(a => a.IsDefault) ?? addressDtos.FirstOrDefault();

            // 4. Random realistic UK courier shipping fee (£3.50 ~ £5.99)
            decimal[] realisticFees = new[] { 3.50m, 3.80m, 3.99m, 4.20m, 4.50m, 4.80m, 4.99m, 5.20m, 5.50m };
            decimal shippingFee = realisticFees[Random.Shared.Next(realisticFees.Length)];
            decimal totalAmount = subtotal + shippingFee;

            return Json(new CheckoutPreviewDto
            {
                Success = true,
                IsAuth = true,
                HasAddress = addressDtos.Any(),
                SelectedAddressId = defaultAddress?.Id,
                Addresses = addressDtos,
                Items = itemDtos,
                Subtotal = subtotal,
                FormattedSubtotal = $"£{subtotal:0.00}",
                ShippingFee = shippingFee,
                FormattedShippingFee = $"£{shippingFee:0.00}",
                TotalAmount = totalAmount,
                FormattedTotalAmount = $"£{totalAmount:0.00}"
            });
        }

        // =========================================================================
        // 7. QUICK ADD ADDRESS (During Checkout Modal)
        // =========================================================================
        [HttpPost]
        public async Task<IActionResult> QuickAddAddress([FromBody] AddressAndCheckoutRequest req)
        {
            if (!User.Identity?.IsAuthenticated ?? true)
            {
                return Json(new { success = false, message = "Please sign in to add address." });
            }

            var user = await _userManager.GetUserAsync(User);
            if (user == null) return Challenge();

            if (!ModelState.IsValid)
            {
                var errors = string.Join("; ", ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage));
                return Json(new { success = false, message = errors });
            }

            using var transaction = await _db.Database.BeginTransactionAsync();
            try
            {
                var existingAddresses = await _db.UserAddresses
                    .Where(a => a.UserId == user.Id && !a.IsDeleted)
                    .ToListAsync();

                foreach (var a in existingAddresses)
                {
                    a.IsDefault = false;
                }

                var newAddress = new UserAddress
                {
                    UserId = user.Id,
                    RecipientName = req.RecipientName.Trim(),
                    ReceiverName = req.RecipientName.Trim(),
                    Phone = req.Phone.Trim(),
                    AddressLine1 = req.AddressLine1.Trim(),
                    AddressLine2 = req.AddressLine2?.Trim(),
                    City = req.City.Trim(),
                    PostalCode = req.PostalCode.Trim().ToUpperInvariant(),
                    DetailAddress = $"{req.AddressLine1.Trim()}, {(string.IsNullOrWhiteSpace(req.AddressLine2) ? "" : req.AddressLine2.Trim() + ", ")}{req.City.Trim()}, {req.PostalCode.Trim().ToUpperInvariant()}",
                    IsDefault = true,
                    IsDeleted = false,
                    CreatedAt = DateTime.UtcNow
                };

                _db.UserAddresses.Add(newAddress);
                await _db.SaveChangesAsync();
                await transaction.CommitAsync();

                var allAddresses = await _db.UserAddresses
                    .Where(a => a.UserId == user.Id && !a.IsDeleted)
                    .OrderByDescending(a => a.IsDefault)
                    .ThenByDescending(a => a.CreatedAt)
                    .Select(a => new AddressSummaryDto
                    {
                        Id = a.Id,
                        RecipientName = a.DisplayRecipient,
                        Phone = a.Phone,
                        AddressLine1 = a.AddressLine1 ?? "",
                        AddressLine2 = a.AddressLine2,
                        City = a.City ?? "",
                        PostalCode = a.PostalCode ?? "",
                        FormattedAddress = a.FormattedAddress,
                        IsDefault = a.IsDefault
                    }).ToListAsync();

                return Json(new
                {
                    success = true,
                    message = "Address added successfully.",
                    selectedAddressId = newAddress.Id,
                    addresses = allAddresses
                });
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                _logger.LogError(ex, "Failed to quick-add address for user {UserId}", user.Id);
                return Json(new { success = false, message = "Could not save address: " + ex.Message });
            }
        }

        // =========================================================================
        // 8. PLACE ORDER: Pay Now (PendingShipment) OR Cancel / Pay Later (PendingPayment with 1-hr countdown)
        // =========================================================================
        [HttpPost]
        public async Task<IActionResult> PlaceOrder([FromBody] PlaceOrderRequest req)
        {
            if (!User.Identity?.IsAuthenticated ?? true)
            {
                return Json(new { success = false, isAuth = false, message = "Please sign in to complete your order." });
            }

            var user = await _userManager.GetUserAsync(User);
            if (user == null) return Challenge();

            // 1. Fetch address
            var address = await _db.UserAddresses
                .FirstOrDefaultAsync(a => a.Id == req.AddressId && a.UserId == user.Id && !a.IsDeleted);

            if (address == null)
            {
                address = await _db.UserAddresses
                    .Where(a => a.UserId == user.Id && !a.IsDeleted)
                    .OrderByDescending(a => a.IsDefault)
                    .FirstOrDefaultAsync();

                if (address == null)
                {
                    return Json(new { success = false, message = "Please select or add a valid delivery address." });
                }
            }

            // 2. Fetch selected cart items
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
                return Json(new { success = false, message = "No vinyl items selected from your crate." });
            }

            using var transaction = await _db.Database.BeginTransactionAsync();
            try
            {
                // 3. Stock check & reservation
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

                    // Stock is deducted/reserved
                    vinyl.Stock -= item.Count;
                }

                var defaultSeller = await _db.Users.FirstOrDefaultAsync(u => u.Email == "seller@popfetti.com") ?? user;
                var sellerGroups = cartItems.GroupBy(c => !string.IsNullOrEmpty(c.Vinyl?.SellerId) ? c.Vinyl.SellerId : defaultSeller.Id).ToList();

                var createdOrderNumbers = new List<string>();
                var createdOrderIds = new List<long>();
                decimal grandTotal = 0m;
                string formattedAddress = address.FormattedAddress;

                decimal totalShippingFee = req.ShippingFee > 0 ? req.ShippingFee : 3.99m;
                decimal perGroupShipping = Math.Round(totalShippingFee / sellerGroups.Count, 2);

                int groupIndex = 0;
                foreach (var group in sellerGroups)
                {
                    groupIndex++;
                    string sellerId = group.Key;
                    string orderNo = $"ORD-{DateTime.UtcNow:yyyyMMdd}-{Random.Shared.Next(10000, 99999)}";
                    decimal itemsTotal = group.Sum(i => i.Vinyl!.Price * i.Count);

                    decimal groupShipping = (groupIndex == sellerGroups.Count)
                        ? (totalShippingFee - (perGroupShipping * (sellerGroups.Count - 1)))
                        : perGroupShipping;

                    decimal orderTotal = itemsTotal + groupShipping;
                    grandTotal += orderTotal;

                    var order = new Orders
                    {
                        OrderNo = orderNo,
                        BuyerId = user.Id,
                        SellerId = sellerId,
                        TotalAmount = orderTotal,
                        ShippingFee = groupShipping,
                        Status = req.PayNow ? SD.Order_PendingShipment : SD.Order_PendingPayment,
                        ReceiverName = address.DisplayRecipient,
                        ReceiverPhone = address.Phone,
                        ReceiverAddress = formattedAddress,
                        PayTime = req.PayNow ? DateTime.UtcNow : null,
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

                // Remove purchased items from crate
                _db.ShoppingCarts.RemoveRange(cartItems);
                await _db.SaveChangesAsync();

                await transaction.CommitAsync();

                _logger.LogInformation("Order(s) placed: {OrderNos}, Buyer: {BuyerId}, Status: {Status}, Total: £{Total:0.00}",
                    string.Join(", ", createdOrderNumbers), user.Id, req.PayNow ? "PendingShipment" : "PendingPayment", grandTotal);

                return Json(new
                {
                    success = true,
                    payNow = req.PayNow,
                    message = req.PayNow ? "Payment Successful!" : "Order placed into Pending Payment (1-Minute Countdown).",
                    totalPaid = $"£{grandTotal:0.00}",
                    orderId = createdOrderIds.FirstOrDefault(),
                    orderIds = createdOrderIds,
                    orderNumbers = createdOrderNumbers,
                    myOrdersUrl = Url.Action("MyOrders", "Account", new { status = req.PayNow ? "PendingShipment" : "PendingPayment" })
                });
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                _logger.LogError(ex, "PlaceOrder failed for user {UserId}", user.Id);
                return Json(new { success = false, message = ex.Message });
            }
        }

        // =========================================================================
        // 9. PAY PENDING ORDER (1-Minute Window Check & Immediate Fulfillment Transition)
        // =========================================================================
        [HttpPost]
        public async Task<IActionResult> PayPendingOrder([FromBody] PayPendingOrderRequest req)
        {
            if (!User.Identity?.IsAuthenticated ?? true)
            {
                return Json(new { success = false, message = "Please sign in first." });
            }

            var user = await _userManager.GetUserAsync(User);
            if (user == null) return Challenge();

            var order = await _db.Orders
                .Include(o => o.OrderItems)
                .FirstOrDefaultAsync(o => o.Id == req.OrderId && o.BuyerId == user.Id);

            if (order == null)
            {
                return Json(new { success = false, message = "Order not found or unauthorized." });
            }

            if (order.Status != SD.Order_PendingPayment)
            {
                return Json(new { success = false, message = $"Order is in '{order.Status}' status and cannot be paid." });
            }

            // Check if 1-minute expiration exceeded
            if (DateTime.UtcNow > order.CreatedAt.AddMinutes(1))
            {
                order.Status = SD.Order_Closed;
                foreach (var item in order.OrderItems)
                {
                    var vinyl = await _db.MusicVinyls.FirstOrDefaultAsync(v => v.Id == item.VinylId);
                    if (vinyl != null)
                    {
                        vinyl.Stock += item.Quantity;
                    }
                }
                await _db.SaveChangesAsync();

                return Json(new
                {
                    success = false,
                    expired = true,
                    message = "This order exceeded the 1-minute payment limit and has been automatically voided."
                });
            }

            order.Status = SD.Order_PendingShipment;
            order.PayTime = DateTime.UtcNow;
            await _db.SaveChangesAsync();

            _logger.LogInformation("Buyer {UserId} completed payment for Pending Order #{OrderNo}", user.Id, order.OrderNo);

            return Json(new
            {
                success = true,
                message = "Payment Successful! Order is now queued for packaging.",
                orderNo = order.OrderNo,
                totalPaid = $"£{order.TotalAmount:0.00}",
                paidAt = order.PayTime?.ToString("MMM dd, yyyy HH:mm")
            });
        }

        // =========================================================================
        // 10. CANCEL PENDING ORDER (Buyer manual cancel & inventory release)
        // =========================================================================
        [HttpPost]
        public async Task<IActionResult> CancelPendingOrder([FromBody] CancelPendingOrderRequest req)
        {
            if (!User.Identity?.IsAuthenticated ?? true)
            {
                return Json(new { success = false, message = "Please sign in first." });
            }

            var user = await _userManager.GetUserAsync(User);
            if (user == null) return Challenge();

            var order = await _db.Orders
                .Include(o => o.OrderItems)
                .FirstOrDefaultAsync(o => o.Id == req.OrderId && o.BuyerId == user.Id);

            if (order == null)
            {
                return Json(new { success = false, message = "Order not found or unauthorized." });
            }

            if (order.Status != SD.Order_PendingPayment)
            {
                return Json(new { success = false, message = $"Only Pending Payment orders can be cancelled. Current status: '{order.Status}'." });
            }

            order.Status = SD.Order_Closed;
            foreach (var item in order.OrderItems)
            {
                var vinyl = await _db.MusicVinyls.FirstOrDefaultAsync(v => v.Id == item.VinylId);
                if (vinyl != null)
                {
                    vinyl.Stock += item.Quantity;
                }
            }

            await _db.SaveChangesAsync();

            _logger.LogInformation("Buyer {UserId} cancelled Pending Order #{OrderNo}", user.Id, order.OrderNo);

            return Json(new
            {
                success = true,
                message = $"Order #{order.OrderNo} has been cancelled and stock released."
            });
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

