// Author: Lihuan Teng (Checkout & Fulfillment Specialist) | Cart Business Service (Server-Side Price Validation, Inventory Lock, Checkout Preview)` |
using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Popfetti.DataAccess.Data;
using Popfetti.Models;
using Popfetti.Models.ViewModels;
using Popfetti.Services.Interfaces;
using Popfetti.Utility;

namespace Popfetti.Services.Implementations
{
    public class CartService : ICartService
    {
        private readonly ApplicationDbContext _db;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly ILogger<CartService> _logger;

        public CartService(
            ApplicationDbContext db,
            UserManager<ApplicationUser> userManager,
            ILogger<CartService> logger)
        {
            _db = db;
            _userManager = userManager;
            _logger = logger;
        }

        public async Task<CartSummaryDto> GetCartAsync(ClaimsPrincipal userPrincipal)
        {
            if (!userPrincipal.Identity?.IsAuthenticated ?? true)
            {
                return new CartSummaryDto
                {
                    Success = true,
                    IsAuth = false,
                    TotalCount = 0,
                    Subtotal = 0m,
                    FormattedSubtotal = "£0.00",
                    Items = new List<CartItemDto>(),
                    Message = "Guest user"
                };
            }

            var user = await _userManager.GetUserAsync(userPrincipal);
            if (user == null)
            {
                return new CartSummaryDto
                {
                    Success = true,
                    IsAuth = false,
                    TotalCount = 0,
                    Subtotal = 0m,
                    FormattedSubtotal = "£0.00",
                    Items = new List<CartItemDto>()
                };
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

            return new CartSummaryDto
            {
                Success = true,
                IsAuth = true,
                TotalCount = totalCount,
                Subtotal = subtotal,
                FormattedSubtotal = $"£{subtotal:0.00}",
                Items = dtoList
            };
        }

        public async Task<object> GetCountAsync(ClaimsPrincipal userPrincipal)
        {
            if (!userPrincipal.Identity?.IsAuthenticated ?? true)
            {
                return new { success = true, isAuth = false, count = 0 };
            }

            var user = await _userManager.GetUserAsync(userPrincipal);
            if (user == null)
            {
                return new { success = true, isAuth = false, count = 0 };
            }

            int count = await _db.ShoppingCarts
                .Where(c => c.ApplicationUserId == user.Id)
                .SumAsync(c => (int?)c.Count) ?? 0;

            return new { success = true, isAuth = true, count = count };
        }

        public async Task<object> AddToCartAsync(ClaimsPrincipal userPrincipal, AddToCartRequest req, string returnUrl)
        {
            if (!userPrincipal.Identity?.IsAuthenticated ?? true)
            {
                return new
                {
                    success = false,
                    isAuth = false,
                    message = "Please sign in to add vinyl pressings to your crate.",
                    loginUrl = $"/Account/Login?returnUrl={Uri.EscapeDataString(returnUrl)}"
                };
            }

            var user = await _userManager.GetUserAsync(userPrincipal);
            if (user == null)
            {
                return new
                {
                    success = false,
                    isAuth = false,
                    message = "User session expired.",
                    loginUrl = $"/Account/Login?returnUrl={Uri.EscapeDataString(returnUrl)}"
                };
            }

            var vinyl = await _db.MusicVinyls.FirstOrDefaultAsync(v => v.Id == req.VinylId);
            if (vinyl == null)
            {
                return new { success = false, message = "Vinyl release not found." };
            }

            if (vinyl.Status != SD.Status_Active || vinyl.AuditStatus != SD.Audit_Approved)
            {
                return new { success = false, message = "This vinyl pressing is currently unavailable for purchase." };
            }

            if (vinyl.Stock < 1)
            {
                return new { success = false, message = "Sold out! This record is currently out of stock." };
            }

            var cartItem = await _db.ShoppingCarts
                .FirstOrDefaultAsync(c => c.ApplicationUserId == user.Id && c.VinylId == req.VinylId);

            int requestedCount = req.Count < 1 ? 1 : req.Count;

            if (cartItem == null)
            {
                if (requestedCount > vinyl.Stock)
                {
                    return new { success = false, message = $"Only {vinyl.Stock} copies left in stock." };
                }

                cartItem = new ShoppingCart
                {
                    ApplicationUserId = user.Id,
                    VinylId = req.VinylId,
                    Count = requestedCount,
                    CreatedAt = DateTime.UtcNow
                };
                _db.ShoppingCarts.Add(cartItem);
            }
            else
            {
                if (cartItem.Count + requestedCount > vinyl.Stock)
                {
                    return new
                    {
                        success = false,
                        message = $"You already have {cartItem.Count} in your crate. Maximum available stock is {vinyl.Stock}."
                    };
                }
                cartItem.Count += requestedCount;
            }

            await _db.SaveChangesAsync();

            int totalCount = await _db.ShoppingCarts
                .Where(c => c.ApplicationUserId == user.Id)
                .SumAsync(c => (int?)c.Count) ?? 0;

            var cartSummary = await GetCartAsync(userPrincipal);

            return new
            {
                success = true,
                isAuth = true,
                message = $"'{vinyl.Title}' added to your crate.",
                totalCount = totalCount,
                subtotal = cartSummary.Subtotal,
                formattedSubtotal = cartSummary.FormattedSubtotal,
                items = cartSummary.Items,
                cart = cartSummary
            };
        }

        public async Task<object> UpdateQuantityAsync(ClaimsPrincipal userPrincipal, UpdateCartQuantityRequest req)
        {
            if (!userPrincipal.Identity?.IsAuthenticated ?? true)
            {
                return new { success = false, isAuth = false };
            }

            var user = await _userManager.GetUserAsync(userPrincipal);
            if (user == null) return new { success = false, isAuth = false, message = "Unauthorized" };

            var cartItem = await _db.ShoppingCarts
                .Include(c => c.Vinyl)
                .FirstOrDefaultAsync(c => c.Id == req.CartId && c.ApplicationUserId == user.Id);

            if (cartItem == null)
            {
                return new { success = false, message = "Item not found in your crate." };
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
                return await GetCartAsync(userPrincipal);
            }

            if (cartItem.Vinyl != null && newCount > cartItem.Vinyl.Stock)
            {
                return new
                {
                    success = false,
                    message = $"Only {cartItem.Vinyl.Stock} copies available in stock."
                };
            }

            cartItem.Count = newCount;
            await _db.SaveChangesAsync();

            return await GetCartAsync(userPrincipal);
        }

        public async Task<object> RemoveItemAsync(ClaimsPrincipal userPrincipal, long cartId)
        {
            if (!userPrincipal.Identity?.IsAuthenticated ?? true)
            {
                return new { success = false, isAuth = false };
            }

            var user = await _userManager.GetUserAsync(userPrincipal);
            if (user == null) return new { success = false, isAuth = false, message = "Unauthorized" };

            var cartItem = await _db.ShoppingCarts
                .FirstOrDefaultAsync(c => c.Id == cartId && c.ApplicationUserId == user.Id);

            if (cartItem != null)
            {
                _db.ShoppingCarts.Remove(cartItem);
                await _db.SaveChangesAsync();
            }

            return await GetCartAsync(userPrincipal);
        }

        public async Task<object> BatchRemoveAsync(ClaimsPrincipal userPrincipal, BatchRemoveCartItemsRequest req)
        {
            if (!userPrincipal.Identity?.IsAuthenticated ?? true)
            {
                return new { success = false, isAuth = false };
            }

            var user = await _userManager.GetUserAsync(userPrincipal);
            if (user == null) return new { success = false, isAuth = false, message = "Unauthorized" };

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

            return await GetCartAsync(userPrincipal);
        }

        public async Task<object> ClearCartAsync(ClaimsPrincipal userPrincipal)
        {
            if (!userPrincipal.Identity?.IsAuthenticated ?? true)
            {
                return new { success = false, isAuth = false };
            }

            var user = await _userManager.GetUserAsync(userPrincipal);
            if (user == null) return new { success = false, isAuth = false, message = "Unauthorized" };

            var items = await _db.ShoppingCarts
                .Where(c => c.ApplicationUserId == user.Id)
                .ToListAsync();

            if (items.Any())
            {
                _db.ShoppingCarts.RemoveRange(items);
                await _db.SaveChangesAsync();
            }

            return await GetCartAsync(userPrincipal);
        }

        public async Task<CheckoutPreviewDto> GetCheckoutPreviewAsync(ClaimsPrincipal userPrincipal, CheckoutRequest? req, string returnUrl)
        {
            if (!userPrincipal.Identity?.IsAuthenticated ?? true)
            {
                return new CheckoutPreviewDto
                {
                    Success = false,
                    IsAuth = false,
                    Message = "Please sign in to proceed to checkout."
                };
            }

            var user = await _userManager.GetUserAsync(userPrincipal);
            if (user == null)
            {
                return new CheckoutPreviewDto
                {
                    Success = false,
                    IsAuth = false,
                    Message = "User session expired."
                };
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
                return new CheckoutPreviewDto
                {
                    Success = false,
                    Message = "Please select at least one vinyl pressing from your crate to proceed."
                };
            }

            // 2. Stock and availability check
            foreach (var item in cartItems)
            {
                if (item.Vinyl == null || item.Vinyl.Status != SD.Status_Active || item.Vinyl.AuditStatus != SD.Audit_Approved)
                {
                    return new CheckoutPreviewDto
                    {
                        Success = false,
                        Message = $"Pressing '{item.Vinyl?.Title ?? "Unknown"}' is no longer active in our catalog."
                    };
                }
                if (item.Vinyl.Stock < item.Count)
                {
                    return new CheckoutPreviewDto
                    {
                        Success = false,
                        Message = $"Pressing '{item.Vinyl.Title}' only has {item.Vinyl.Stock} copies left. Please adjust your crate."
                    };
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

            // 4. Random realistic UK courier shipping fee (£3.50 ~ £5.50)
            decimal[] realisticFees = new[] { 3.50m, 3.80m, 3.99m, 4.20m, 4.50m, 4.80m, 4.99m, 5.20m, 5.50m };
            decimal shippingFee = realisticFees[Random.Shared.Next(realisticFees.Length)];
            decimal totalAmount = subtotal + shippingFee;

            return new CheckoutPreviewDto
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
            };
        }

        public async Task<object> QuickAddAddressAsync(ClaimsPrincipal userPrincipal, AddressAndCheckoutRequest req)
        {
            if (!userPrincipal.Identity?.IsAuthenticated ?? true)
            {
                return new { success = false, message = "Please sign in to add address." };
            }

            var user = await _userManager.GetUserAsync(userPrincipal);
            if (user == null) return new { success = false, message = "Unauthorized" };

            if (string.IsNullOrWhiteSpace(req.RecipientName) ||
                string.IsNullOrWhiteSpace(req.Phone) ||
                string.IsNullOrWhiteSpace(req.AddressLine1) ||
                string.IsNullOrWhiteSpace(req.City) ||
                string.IsNullOrWhiteSpace(req.PostalCode))
            {
                return new { success = false, message = "Please fill in all required address fields." };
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

                return new
                {
                    success = true,
                    message = "Address added successfully.",
                    selectedAddressId = newAddress.Id,
                    addresses = allAddresses
                };
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                _logger.LogError(ex, "Failed to quick-add address for user {UserId}", user.Id);
                return new { success = false, message = "Could not save address: " + ex.Message };
            }
        }

        public async Task<object> PlaceOrderAsync(ClaimsPrincipal userPrincipal, PlaceOrderRequest req)
        {
            if (!userPrincipal.Identity?.IsAuthenticated ?? true)
            {
                return new { success = false, isAuth = false, message = "Please sign in to complete your order." };
            }

            var user = await _userManager.GetUserAsync(userPrincipal);
            if (user == null) return new { success = false, isAuth = false, message = "Unauthorized" };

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
                    return new { success = false, message = "Please select or add a valid delivery address." };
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
                return new { success = false, message = "No vinyl items selected from your crate." };
            }

            using var transaction = await _db.Database.BeginTransactionAsync();
            try
            {
                // Check stock and deduct
                foreach (var item in cartItems)
                {
                    var vinyl = await _db.MusicVinyls.FirstOrDefaultAsync(v => v.Id == item.VinylId);
                    if (vinyl == null || vinyl.Status != SD.Status_Active || vinyl.AuditStatus != SD.Audit_Approved)
                    {
                        throw new Exception($"Pressing '{item.Vinyl?.Title ?? "Unknown"}' is no longer active in our catalog.");
                    }
                    if (vinyl.Stock < item.Count)
                    {
                        throw new Exception($"Pressing '{vinyl.Title}' only has {vinyl.Stock} copies left. Please adjust your crate.");
                    }

                    vinyl.Stock -= item.Count;
                }

                string formattedAddress = $"{address.AddressLine1}, {(string.IsNullOrEmpty(address.AddressLine2) ? "" : address.AddressLine2 + ", ")}{address.City}, {address.PostalCode}";

                // Group items by Seller
                var sellerGroups = cartItems.GroupBy(c => c.Vinyl!.SellerId).ToList();
                decimal grandTotal = 0m;

                var createdOrderIds = new List<long>();
                var createdOrderNumbers = new List<string>();

                // Create one order per seller
                foreach (var group in sellerGroups)
                {
                    string? sellerId = group.Key;
                    decimal groupSubtotal = group.Sum(c => c.Vinyl!.Price * c.Count);
                    decimal groupShipping = sellerGroups.Count == 1 ? req.ShippingFee : Math.Round(req.ShippingFee / sellerGroups.Count, 2);
                    decimal orderTotal = groupSubtotal + groupShipping;
                    grandTotal += orderTotal;

                    string orderNo = $"PF{DateTime.UtcNow:yyyyMMddHHmmss}{Random.Shared.Next(100, 999)}";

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
                        Carrier = "Royal Mail",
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

                return new
                {
                    success = true,
                    payNow = req.PayNow,
                    message = req.PayNow ? "Payment Successful!" : "Order placed into Pending Payment (1-Minute Countdown).",
                    totalPaid = $"£{grandTotal:0.00}",
                    orderId = createdOrderIds.FirstOrDefault(),
                    orderIds = createdOrderIds,
                    orderNumbers = createdOrderNumbers,
                    myOrdersUrl = $"/Account/MyOrders?status={(req.PayNow ? "PendingShipment" : "PendingPayment")}"
                };
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                _logger.LogError(ex, "PlaceOrder failed for user {UserId}", user.Id);
                return new { success = false, message = ex.Message };
            }
        }

        public async Task<object> PayPendingOrderAsync(ClaimsPrincipal userPrincipal, PayPendingOrderRequest req)
        {
            if (!userPrincipal.Identity?.IsAuthenticated ?? true)
            {
                return new { success = false, message = "Please sign in first." };
            }

            var user = await _userManager.GetUserAsync(userPrincipal);
            if (user == null) return new { success = false, message = "Unauthorized" };

            var order = await _db.Orders
                .Include(o => o.OrderItems)
                .FirstOrDefaultAsync(o => o.Id == req.OrderId && o.BuyerId == user.Id);

            if (order == null)
            {
                return new { success = false, message = "Order not found or unauthorized." };
            }

            if (order.Status != SD.Order_PendingPayment)
            {
                return new { success = false, message = $"Order is in '{order.Status}' status and cannot be paid." };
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

                return new
                {
                    success = false,
                    expired = true,
                    message = "This order exceeded the 1-minute payment limit and has been automatically voided."
                };
            }

            order.Status = SD.Order_PendingShipment;
            order.PayTime = DateTime.UtcNow;
            await _db.SaveChangesAsync();

            _logger.LogInformation("Buyer {UserId} completed payment for Pending Order #{OrderNo}", user.Id, order.OrderNo);

            return new
            {
                success = true,
                message = "Payment Successful! Order is now queued for packaging.",
                orderNo = order.OrderNo,
                totalPaid = $"£{order.TotalAmount:0.00}",
                paidAt = order.PayTime?.ToString("MMM dd, yyyy HH:mm")
            };
        }

        public async Task<object> CancelPendingOrderAsync(ClaimsPrincipal userPrincipal, CancelPendingOrderRequest req)
        {
            if (!userPrincipal.Identity?.IsAuthenticated ?? true)
            {
                return new { success = false, message = "Please sign in first." };
            }

            var user = await _userManager.GetUserAsync(userPrincipal);
            if (user == null) return new { success = false, message = "Unauthorized" };

            var order = await _db.Orders
                .Include(o => o.OrderItems)
                .FirstOrDefaultAsync(o => o.Id == req.OrderId && o.BuyerId == user.Id);

            if (order == null)
            {
                return new { success = false, message = "Order not found or unauthorized." };
            }

            if (order.Status != SD.Order_PendingPayment)
            {
                return new { success = false, message = $"Only Pending Payment orders can be cancelled. Current status: '{order.Status}'." };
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

            return new
            {
                success = true,
                message = $"Order #{order.OrderNo} has been cancelled and stock released."
            };
        }
    }
}
