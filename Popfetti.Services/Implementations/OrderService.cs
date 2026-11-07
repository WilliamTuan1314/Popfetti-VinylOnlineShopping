//Author: Lihuan Teng(Checkout & Fulfillment Specialist) | Order Lifecycle Service(60s Payment Timeout Auto-Void, Inventory Restoration, Royal Mail Tracking)` |
// Author: Jinhao Liu (Merchant Portal & Inventory Specialist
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
    public class OrderService : IOrderService
    {
        private readonly ApplicationDbContext _db;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly ILogger<OrderService> _logger;

        public OrderService(
            ApplicationDbContext db,
            UserManager<ApplicationUser> userManager,
            ILogger<OrderService> logger)
        {
            _db = db;
            _userManager = userManager;
            _logger = logger;
        }

        public async Task<MyOrdersVM> GetBuyerOrdersAsync(ClaimsPrincipal userPrincipal, string status, int page, int pageSize)
        {
            var user = await _userManager.GetUserAsync(userPrincipal);
            if (user == null)
            {
                return new MyOrdersVM();
            }

            if (page < 1) page = 1;
            if (pageSize <= 0) pageSize = 5;

            // Auto-void expired PendingPayment orders (> 1 minute old) and restore inventory
            var expiredOrders = await _db.Orders
                .Include(o => o.OrderItems)
                .Where(o => o.BuyerId == user.Id && o.Status == SD.Order_PendingPayment && o.CreatedAt < DateTime.UtcNow.AddMinutes(-1))
                .ToListAsync();

            if (expiredOrders.Any())
            {
                foreach (var expOrder in expiredOrders)
                {
                    expOrder.Status = SD.Order_Closed;
                    foreach (var item in expOrder.OrderItems)
                    {
                        var vinyl = await _db.MusicVinyls.FirstOrDefaultAsync(v => v.Id == item.VinylId);
                        if (vinyl != null)
                        {
                            vinyl.Stock += item.Quantity;
                        }
                    }
                }
                await _db.SaveChangesAsync();
                _logger.LogInformation("Auto-voided {Count} expired PendingPayment orders for buyer {BuyerId}", expiredOrders.Count, user.Id);
            }

            int totalReviews = await _db.Reviews.CountAsync(r => r.UserId == user.Id);
            int allOrdersCount = await _db.Orders.CountAsync(o => o.BuyerId == user.Id);
            int pendingPaymentCount = await _db.Orders.CountAsync(o => o.BuyerId == user.Id && o.Status == SD.Order_PendingPayment);

            if (string.Equals(status, "Reviewed", StringComparison.OrdinalIgnoreCase))
            {
                var reviewQuery = _db.Reviews
                    .Include(r => r.Vinyl)
                    .Include(r => r.Order)
                        .ThenInclude(o => o.OrderItems)
                    .Where(r => r.UserId == user.Id)
                    .OrderByDescending(r => r.CreatedAt);

                var reviews = await reviewQuery
                    .Skip((page - 1) * pageSize)
                    .Take(pageSize)
                    .ToListAsync();

                var reviewedItems = reviews.Select(r =>
                {
                    var orderItem = r.Order?.OrderItems?.FirstOrDefault(oi => oi.VinylId == r.VinylId);
                    var photos = new List<string>();
                    if (!string.IsNullOrWhiteSpace(r.ImageUrls))
                    {
                        try
                        {
                            photos = System.Text.Json.JsonSerializer.Deserialize<List<string>>(r.ImageUrls) ?? new List<string>();
                        }
                        catch { }
                    }

                    return new BuyerReviewedItemVM
                    {
                        ReviewId = r.Id,
                        OrderId = r.OrderId,
                        OrderNo = r.Order?.OrderNo ?? $"ORD-#{r.OrderId}",
                        VinylId = r.VinylId,
                        Title = orderItem?.TitleSnapshot ?? r.Vinyl?.Title ?? "Collector Vinyl Pressing",
                        Price = orderItem?.PriceSnapshot ?? r.Vinyl?.Price ?? 0m,
                        ImageUrl = orderItem?.ImageSnapshot ?? r.Vinyl?.CoverImage ?? "/images/popfetti-logo.png",
                        Rating = r.Rating,
                        CommentText = r.CommentText,
                        ReviewPhotos = photos,
                        ReviewDate = r.CreatedAt
                    };
                }).ToList();

                return new MyOrdersVM
                {
                    Orders = new List<BuyerOrderCardVM>(),
                    ReviewedItems = reviewedItems,
                    StatusFilter = "Reviewed",
                    TotalOrders = allOrdersCount,
                    TotalReviews = totalReviews,
                    PendingPaymentCount = pendingPaymentCount,
                    PageIndex = page,
                    PageSize = pageSize
                };
            }

            var query = _db.Orders
                .Include(o => o.OrderItems)
                    .ThenInclude(oi => oi.Vinyl)
                .Where(o => o.BuyerId == user.Id)
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(status) && !string.Equals(status, "All", StringComparison.OrdinalIgnoreCase))
            {
                if (status == "PendingShipment")
                {
                    query = query.Where(o => o.Status == "PendingShipment" || o.Status == "Paid");
                }
                else
                {
                    query = query.Where(o => o.Status == status);
                }
            }

            int totalOrders = await query.CountAsync();

            var orders = await query
                .OrderByDescending(o => o.CreatedAt)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            var orderIds = orders.Select(o => o.Id).ToList();
            var userReviews = await _db.Reviews
                .Where(r => r.UserId == user.Id && orderIds.Contains(r.OrderId))
                .Select(r => new { r.OrderId, r.VinylId })
                .ToListAsync();

            var orderCards = orders.Select(o => new BuyerOrderCardVM
            {
                Id = o.Id,
                OrderNo = o.OrderNo,
                TotalAmount = o.TotalAmount,
                ShippingFee = o.ShippingFee,
                Status = o.Status,
                ReceiverName = o.ReceiverName,
                ReceiverPhone = o.ReceiverPhone,
                ReceiverAddress = o.ReceiverAddress,
                Carrier = o.Carrier,
                TrackingNumber = o.TrackingNumber,
                PayTime = o.PayTime,
                ShipTime = o.ShipTime,
                CompleteTime = o.CompleteTime,
                CreatedAt = o.CreatedAt,
                Items = o.OrderItems.Select(oi => new BuyerOrderItemVM
                {
                    Id = oi.Id,
                    VinylId = oi.VinylId,
                    Title = oi.TitleSnapshot,
                    Price = oi.PriceSnapshot,
                    Quantity = oi.Quantity,
                    Subtotal = oi.Subtotal,
                    ImageUrl = oi.ImageSnapshot ?? oi.Vinyl?.CoverImage ?? "/images/popfetti-logo.png",
                    HasReviewed = userReviews.Any(r => r.OrderId == o.Id && r.VinylId == oi.VinylId)
                }).ToList()
            }).ToList();

            return new MyOrdersVM
            {
                Orders = orderCards,
                ReviewedItems = new List<BuyerReviewedItemVM>(),
                StatusFilter = status,
                TotalOrders = totalOrders,
                TotalReviews = totalReviews,
                PendingPaymentCount = pendingPaymentCount,
                PageIndex = page,
                PageSize = pageSize
            };
        }

        public async Task<object> GetOrderTrackingAsync(long orderId)
        {
            var order = await _db.Orders
                .Include(o => o.OrderItems)
                    .ThenInclude(oi => oi.Vinyl)
                .Include(o => o.Buyer)
                .FirstOrDefaultAsync(o => o.Id == orderId);

            if (order == null)
            {
                return new { success = false, message = "Order not found." };
            }

            string originLocation = order.OrderItems.FirstOrDefault()?.Vinyl?.OriginLocation ?? "London, UK";
            if (string.IsNullOrWhiteSpace(originLocation)) originLocation = "London, UK";

            string carrier = string.IsNullOrWhiteSpace(order.Carrier) ? "Royal Mail" : order.Carrier;
            string trackingNumber = string.IsNullOrWhiteSpace(order.TrackingNumber) ? "Pending Fulfillment" : order.TrackingNumber;
            string officialUrl = "https://www.royalmail.com";

            // Extract buyer city and postal code from receiver address or user
            string buyerCity = "London";
            string buyerPostalCode = "UK";
            if (!string.IsNullOrWhiteSpace(order.ReceiverAddress))
            {
                var addrParts = order.ReceiverAddress.Split(new[] { ',', '-' }, StringSplitOptions.RemoveEmptyEntries);
                if (addrParts.Length >= 2)
                {
                    buyerCity = addrParts[^2].Trim();
                    buyerPostalCode = addrParts[^1].Trim();
                }
                else
                {
                    buyerCity = order.ReceiverAddress.Trim();
                }
            }

            var now = DateTime.UtcNow;
            var shippedAt = order.ShipTime;
            var completedAt = order.CompleteTime;
            bool isCompleted = string.Equals(order.Status, "Completed", StringComparison.OrdinalIgnoreCase);
            bool isShipped = string.Equals(order.Status, "Shipped", StringComparison.OrdinalIgnoreCase) || isCompleted;

            // Rule 3: Now >= shipped_at + 15 seconds OR Completed (Dynamic 15s station update simulation)
            bool node3Reached = false;
            DateTime? node3Time = null;
            if (shippedAt.HasValue)
            {
                node3Reached = isCompleted || (now >= shippedAt.Value.AddSeconds(15));
                node3Time = shippedAt.Value.AddSeconds(15);
                if (isCompleted && completedAt.HasValue && node3Time > completedAt.Value)
                {
                    node3Time = shippedAt.Value.AddSeconds(Math.Max(5, (completedAt.Value - shippedAt.Value).TotalSeconds * 0.3));
                }
            }

            // Rule 4: Now >= shipped_at + 30 seconds OR Completed (Next station in 15 seconds)
            bool node4Reached = false;
            DateTime? node4Time = null;
            if (shippedAt.HasValue)
            {
                node4Reached = isCompleted || (now >= shippedAt.Value.AddSeconds(30));
                node4Time = shippedAt.Value.AddSeconds(30);
                if (isCompleted && completedAt.HasValue && node4Time > completedAt.Value)
                {
                    node4Time = shippedAt.Value.AddSeconds(Math.Max(10, (completedAt.Value - shippedAt.Value).TotalSeconds * 0.7));
                }
            }

            // Rule 5: Only when buyer clicks confirm receipt (Completed)
            bool node5Reached = isCompleted && completedAt.HasValue;

            // Determine current active node (pulsing glow on highest reached step)
            int currentActiveStep = 1;
            if (node5Reached) currentActiveStep = 5;
            else if (node4Reached) currentActiveStep = 4;
            else if (node3Reached) currentActiveStep = 3;
            else if (isShipped) currentActiveStep = 2;

            var nodes = new List<TimelineNodeVM>
            {
                new TimelineNodeVM
                {
                    StepIndex = 1,
                    Title = "Order Packaged & Acoustic Verified",
                    Description = "Order confirmed. Acoustic protective packaging completed at merchant warehouse.",
                    FormattedTime = (order.PayTime ?? order.CreatedAt).ToString("MMM dd, yyyy HH:mm:ss"),
                    IsReached = true,
                    IsCurrentActive = (currentActiveStep == 1),
                    IsFutureEstimated = false
                },
                new TimelineNodeVM
                {
                    StepIndex = 2,
                    Title = $"Handed Over to Carrier [{carrier}]",
                    Description = $"Parcel picked up by [{carrier}] (Tracking: {trackingNumber}) and departed from [{originLocation}].",
                    FormattedTime = shippedAt?.ToString("MMM dd, yyyy HH:mm:ss") ?? (isShipped ? now.ToString("MMM dd, yyyy HH:mm:ss") : "Estimated Next Step"),
                    IsReached = isShipped,
                    IsCurrentActive = (currentActiveStep == 2),
                    IsFutureEstimated = !isShipped
                },
                new TimelineNodeVM
                {
                    StepIndex = 3,
                    Title = "Departed Regional Sorting Hub",
                    Description = $"Processed at [{originLocation}] Regional Distribution Hub. In transit to destination [{buyerCity}].",
                    FormattedTime = node3Reached ? node3Time?.ToString("MMM dd, yyyy HH:mm:ss") ?? "" : "Estimated Next Step (+15s)",
                    IsReached = node3Reached,
                    IsCurrentActive = (currentActiveStep == 3),
                    IsFutureEstimated = !node3Reached
                },
                new TimelineNodeVM
                {
                    StepIndex = 4,
                    Title = "Arrival at Local Delivery Depot & Out for Delivery",
                    Description = $"Arrived at local delivery depot in [{buyerCity}, {buyerPostalCode}]. Courier is out for delivery.",
                    FormattedTime = node4Reached ? node4Time?.ToString("MMM dd, yyyy HH:mm:ss") ?? "" : "Estimated Next Step (+30s)",
                    IsReached = node4Reached,
                    IsCurrentActive = (currentActiveStep == 4),
                    IsFutureEstimated = !node4Reached
                },
                new TimelineNodeVM
                {
                    StepIndex = 5,
                    Title = "Delivered & Signed",
                    Description = $"Delivered. Parcel signed and confirmed receipt by [{order.ReceiverName}].",
                    FormattedTime = node5Reached ? completedAt?.ToString("MMM dd, yyyy HH:mm:ss") ?? "" : "Awaiting Collector Confirmation",
                    IsReached = node5Reached,
                    IsCurrentActive = (currentActiveStep == 5),
                    IsFutureEstimated = !node5Reached
                }
            };

            // Order in reverse chronological: newest at top
            nodes.Reverse();

            return new
            {
                success = true,
                tracking = new
                {
                    orderId = order.Id,
                    orderNo = order.OrderNo,
                    carrier = carrier,
                    trackingNumber = trackingNumber,
                    officialTrackingUrl = officialUrl,
                    originLocation = originLocation,
                    destinationCity = buyerCity,
                    destinationPostalCode = buyerPostalCode,
                    recipientName = order.ReceiverName,
                    status = order.Status,
                    shippedAt = shippedAt?.ToString("MMM dd, yyyy HH:mm"),
                    completedAt = completedAt?.ToString("MMM dd, yyyy HH:mm"),
                    nodes = nodes
                }
            };
        }

        public async Task<object> ConfirmReceiptAsync(ClaimsPrincipal userPrincipal, long orderId)
        {
            var user = await _userManager.GetUserAsync(userPrincipal);
            if (user == null) return new { success = false, message = "Unauthorized" };

            var order = await _db.Orders
                .Include(o => o.OrderItems)
                .FirstOrDefaultAsync(o => o.Id == orderId && o.BuyerId == user.Id);
            if (order == null)
            {
                return new { success = false, message = "Order not found or unauthorized." };
            }

            if (order.Status != SD.Order_Shipped)
            {
                return new { success = false, message = $"Order is in '{order.Status}' status and cannot be confirmed." };
            }

            order.Status = SD.Order_Completed;
            order.CompleteTime = DateTime.UtcNow;
            await _db.SaveChangesAsync();

            _logger.LogInformation("Buyer {UserId} confirmed receipt of Order #{OrderNo}", user.Id, order.OrderNo);

            var firstItem = order.OrderItems.FirstOrDefault();

            return new
            {
                success = true,
                message = "Receipt confirmed! Order has been completed. You can now share your review and impressions.",
                completedAt = order.CompleteTime?.ToString("MMM dd, yyyy HH:mm"),
                firstVinylId = firstItem?.VinylId,
                firstVinylTitle = firstItem?.TitleSnapshot,
                firstVinylCover = firstItem?.ImageSnapshot
            };
        }

        public async Task<object> SubmitReviewAsync(ClaimsPrincipal userPrincipal, SubmitReviewRequest request, string webRootPath)
        {
            var user = await _userManager.GetUserAsync(userPrincipal);
            if (user == null) return new { success = false, message = "Unauthorized" };

            var order = await _db.Orders
                .Include(o => o.OrderItems)
                .FirstOrDefaultAsync(o => o.Id == request.OrderId && o.BuyerId == user.Id);

            if (order == null || order.Status != SD.Order_Completed)
            {
                return new { success = false, message = "Reviews can only be submitted for completed orders." };
            }

            bool itemBelongs = order.OrderItems.Any(oi => oi.VinylId == request.VinylId);
            if (!itemBelongs)
            {
                return new { success = false, message = "This vinyl is not part of the specified order." };
            }

            bool alreadyReviewed = await _db.Reviews.AnyAsync(r => r.OrderId == request.OrderId && r.VinylId == request.VinylId && r.UserId == user.Id);
            string successMessage = alreadyReviewed
                ? "Thank you! Your additional review has been successfully published."
                : "Thank you! Your vinyl review and acoustic impressions have been published.";

            var photoUrls = new List<string>();

            // Process uploaded photo files (up to 3 photos)
            if (request.PhotoFiles != null && request.PhotoFiles.Count > 0)
            {
                string uploadsFolder = Path.Combine(webRootPath, "uploads", "reviews");
                if (!Directory.Exists(uploadsFolder))
                {
                    Directory.CreateDirectory(uploadsFolder);
                }

                foreach (var file in request.PhotoFiles.Take(3))
                {
                    if (file.Length > 0 && file.Length <= 4 * 1024 * 1024)
                    {
                        using var stream = file.OpenReadStream();
                        if (FileValidator.IsValidImageMagicNumber(stream, out string extension))
                        {
                            string uniqueFileName = $"{Guid.NewGuid():N}{extension}";
                            string filePath = Path.Combine(uploadsFolder, uniqueFileName);
                            using (var fileStream = new FileStream(filePath, FileMode.Create))
                            {
                                stream.Position = 0;
                                await stream.CopyToAsync(fileStream);
                            }
                            photoUrls.Add($"/uploads/reviews/{uniqueFileName}");
                        }
                    }
                }
            }

            // Process URL input if provided
            if (!string.IsNullOrWhiteSpace(request.ImageUrls))
            {
                var splits = request.ImageUrls.Split(new[] { ',', ';', '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
                foreach (var s in splits)
                {
                    var clean = s.Trim();
                    if (!string.IsNullOrWhiteSpace(clean) && !photoUrls.Contains(clean))
                    {
                        photoUrls.Add(clean);
                    }
                }
            }

            string? finalImageUrls = photoUrls.Count > 0 ? System.Text.Json.JsonSerializer.Serialize(photoUrls) : null;

            var review = new Review
            {
                OrderId = request.OrderId,
                VinylId = request.VinylId,
                UserId = user.Id,
                Rating = request.Rating,
                CommentText = alreadyReviewed
                    ? $"[Additional Review] {request.CommentText.Trim()}"
                    : request.CommentText.Trim(),
                ImageUrls = finalImageUrls,
                CreatedAt = DateTime.UtcNow
            };

            _db.Reviews.Add(review);
            await _db.SaveChangesAsync();

            _logger.LogInformation("Buyer {UserId} submitted review for vinyl #{VinylId} on order #{OrderId} with rating {Rating} (IsAppend: {IsAppend})",
                user.Id, request.VinylId, request.OrderId, request.Rating, alreadyReviewed);

            return new
            {
                success = true,
                message = successMessage
            };
        }

        public async Task<SellerFulfillmentVM> GetSellerFulfillmentOrdersAsync(ClaimsPrincipal sellerPrincipal, string? q, string status, int page, int pageSize)
        {
            var seller = await _userManager.GetUserAsync(sellerPrincipal);
            if (seller == null) return new SellerFulfillmentVM();
            string sellerId = seller.Id;

            if (page < 1) page = 1;
            if (pageSize != 8 && pageSize != 15 && pageSize != 20 && pageSize != 30 && pageSize != 50) pageSize = 8;

            var query = _db.Orders
                .Include(o => o.Buyer)
                .Include(o => o.OrderItems.Where(oi => oi.SellerId == sellerId))
                .Where(o => o.SellerId == sellerId || o.OrderItems.Any(oi => oi.SellerId == sellerId))
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(q))
            {
                string kw = q.Trim().ToLower();
                query = query.Where(o =>
                    o.OrderNo.ToLower().Contains(kw) ||
                    o.ReceiverName.ToLower().Contains(kw) ||
                    (o.Buyer != null && o.Buyer.Email != null && o.Buyer.Email.ToLower().Contains(kw)) ||
                    (o.TrackingNumber != null && o.TrackingNumber.ToLower().Contains(kw)));
            }

            if (!string.IsNullOrWhiteSpace(status) && !string.Equals(status, "All", StringComparison.OrdinalIgnoreCase))
            {
                if (status == "PendingShipment")
                {
                    query = query.Where(o => o.Status == "PendingShipment" || o.Status == "Paid");
                }
                else
                {
                    query = query.Where(o => o.Status == status);
                }
            }

            int totalOrders = await query.CountAsync();

            var orders = await query
                .OrderByDescending(o => o.CreatedAt)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            return new SellerFulfillmentVM
            {
                Orders = orders,
                TotalOrders = totalOrders,
                PageIndex = page,
                PageSize = pageSize,
                SearchTerm = q,
                StatusFilter = status
            };
        }

        public async Task<object> DispatchOrderAsync(ClaimsPrincipal sellerPrincipal, DispatchOrderRequest request)
        {
            var seller = await _userManager.GetUserAsync(sellerPrincipal);
            if (seller == null) return new { success = false, message = "Unauthorized" };

            if (string.IsNullOrWhiteSpace(request.TrackingNumber))
            {
                return new { success = false, message = "Tracking number is mandatory." };
            }

            if (string.IsNullOrWhiteSpace(request.Carrier))
            {
                request.Carrier = "Royal Mail";
            }

            var order = await _db.Orders
                .FirstOrDefaultAsync(o => o.Id == request.OrderId && (o.SellerId == seller.Id || o.OrderItems.Any(oi => oi.SellerId == seller.Id)));

            if (order == null)
            {
                return new { success = false, message = "Order not found or unauthorized." };
            }

            // Idempotent check
            if (order.Status == SD.Order_Shipped || order.Status == SD.Order_Completed)
            {
                return new
                {
                    success = true,
                    message = $"Order #{order.OrderNo} is already marked as dispatched.",
                    shippedAt = order.ShipTime?.ToString("yyyy-MM-dd HH:mm")
                };
            }

            order.Carrier = request.Carrier.Trim();
            order.TrackingNumber = request.TrackingNumber.Trim();
            order.ShipTime = DateTime.UtcNow;
            order.Status = SD.Order_Shipped;

            await _db.SaveChangesAsync();
            _logger.LogInformation("Seller {SellerId} dispatched Order #{OrderNo} with {Carrier} ({Tracking})",
                seller.Id, order.OrderNo, order.Carrier, order.TrackingNumber);

            return new
            {
                success = true,
                message = $"Order #{order.OrderNo} dispatched successfully via {order.Carrier}.",
                shippedAt = order.ShipTime?.ToString("yyyy-MM-dd HH:mm")
            };
        }
    }
}
