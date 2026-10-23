using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Popfetti.DataAccess.Data;
using Popfetti.Models;
using Popfetti.Models.ViewModels;
using Popfetti.Utility;

namespace Popfetti.web.Controllers
{
    [Authorize(Roles = SD.Role_Seller)]
    public class SellerController : Controller
    {
        private readonly ApplicationDbContext _db;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly ILogger<SellerController> _logger;

        public SellerController(
            ApplicationDbContext db,
            UserManager<ApplicationUser> userManager,
            ILogger<SellerController> logger)
        {
            _db = db;
            _userManager = userManager;
            _logger = logger;
        }

        // =========================================================================
        // 1. SELLER DASHBOARD (/Seller/Dashboard)
        // =========================================================================
        [HttpGet]
        public async Task<IActionResult> Dashboard()
        {
            var seller = await _userManager.GetUserAsync(User);
            if (seller == null) return Challenge();
            string sellerId = seller.Id;
            ViewBag.SellerShopName = seller.ShopName ?? "";

            var now = DateTime.UtcNow;
            var todayUtc = now.Date;

            // 1. Active Listings
            var activeListingsCount = await _db.MusicVinyls
                .CountAsync(v => v.SellerId == sellerId && v.Status == SD.Status_Active && v.AuditStatus == SD.Audit_Approved);

            // 2. Pending Shipments
            var pendingShipmentsCount = await _db.Orders
                .Where(o => (o.Status == SD.Order_PendingShipment || o.Status == "Paid") &&
                            o.OrderItems.Any(oi => oi.SellerId == sellerId))
                .CountAsync();

            // 3. Revenue Overview: Total & Today's Sales
            var sellerOrderItems = await _db.OrderItems
                .Include(oi => oi.Order)
                .Where(oi => oi.SellerId == sellerId &&
                             oi.Order != null &&
                             oi.Order.Status != "Cancelled" &&
                             oi.Order.Status != "Closed")
                .ToListAsync();

            decimal totalRevenue = sellerOrderItems.Sum(oi => oi.Subtotal);
            decimal todaySales = sellerOrderItems
                .Where(oi => oi.Order!.CreatedAt.Date == todayUtc)
                .Sum(oi => oi.Subtotal);

            // 4. 30-Day Trend for ECharts: Revenue (£) & Units Sold
            var trendDates = new List<string>();
            var dailyRevenue = new List<decimal>();
            var dailyUnits = new List<int>();

            for (int i = 29; i >= 0; i--)
            {
                var targetDate = todayUtc.AddDays(-i);
                trendDates.Add(targetDate.ToString("MM/dd"));

                var dayItems = sellerOrderItems
                    .Where(oi => oi.Order!.CreatedAt.Date == targetDate)
                    .ToList();

                decimal dayRev = dayItems.Sum(oi => oi.Subtotal);
                int dayUnitCount = dayItems.Sum(oi => oi.Quantity);

                dailyRevenue.Add(dayRev);
                dailyUnits.Add(dayUnitCount);
            }

            // 5. Inventory Health Distribution for Donut Chart
            var sellerAllVinyls = await _db.MusicVinyls
                .Where(v => v.SellerId == sellerId)
                .ToListAsync();

            int activeCount = sellerAllVinyls.Count(v => v.Status == SD.Status_Active && v.Stock >= 5);
            int lowStockCount = sellerAllVinyls.Count(v => v.Status == SD.Status_Active && v.Stock > 0 && v.Stock < 5);
            int soldOutCount = sellerAllVinyls.Count(v => v.Status == SD.Status_Active && v.Stock == 0);
            int draftCount = sellerAllVinyls.Count(v => v.Status == SD.Status_Draft);
            int archivedCount = sellerAllVinyls.Count(v => v.Status == SD.Status_Archived);

            var inventoryHealth = new List<ChartItemVM>
            {
                new ChartItemVM { Name = "Active (Normal)", Value = activeCount },
                new ChartItemVM { Name = "Low Stock (<5)", Value = lowStockCount },
                new ChartItemVM { Name = "Sold Out", Value = soldOutCount },
                new ChartItemVM { Name = "Draft", Value = draftCount },
                new ChartItemVM { Name = "Archived", Value = archivedCount }
            };

            // 6. Recent Orders & Listings
            var recentOrders = await _db.Orders
                .Include(o => o.Buyer)
                .Include(o => o.OrderItems)
                .Where(o => o.SellerId == sellerId || o.OrderItems.Any(oi => oi.SellerId == sellerId))
                .OrderByDescending(o => o.CreatedAt)
                .Take(5)
                .ToListAsync();

            var recentListings = await _db.MusicVinyls
                .Include(v => v.Genre)
                .Include(v => v.VinylType)
                .Where(v => v.SellerId == sellerId)
                .OrderByDescending(v => v.CreatedAt)
                .Take(5)
                .ToListAsync();

            var vm = new SellerDashboardVM
            {
                ActiveListingsCount = activeListingsCount,
                PendingShipmentsCount = pendingShipmentsCount,
                TotalRevenue = totalRevenue,
                TodaySales = todaySales,
                TrendDates = trendDates,
                DailyRevenue = dailyRevenue,
                DailyUnits = dailyUnits,
                InventoryHealth = inventoryHealth,
                RecentOrders = recentOrders,
                RecentListings = recentListings
            };

            return View(vm);
        }

        // =========================================================================
        // 2. VINYL CATALOG MANAGEMENT (/Seller/Catalog)
        // =========================================================================
        [HttpGet]
        public async Task<IActionResult> Catalog(
            string? q = null,
            string status = "All",
            int? genreId = null,
            int? typeId = null,
            int page = 1,
            int pageSize = 10)
        {
            var seller = await _userManager.GetUserAsync(User);
            if (seller == null) return Challenge();
            string sellerId = seller.Id;
            ViewBag.SellerShopName = seller.ShopName ?? "";

            if (page < 1) page = 1;
            if (pageSize != 10 && pageSize != 20 && pageSize != 30 && pageSize != 50) pageSize = 10;

            var query = _db.MusicVinyls
                .Include(v => v.Genre)
                .Include(v => v.VinylType)
                .Where(v => v.SellerId == sellerId)
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(q))
            {
                string kw = q.Trim().ToLower();
                query = query.Where(v =>
                    v.Title.ToLower().Contains(kw) ||
                    (v.Artist != null && v.Artist.ToLower().Contains(kw)) ||
                    (v.Composer != null && v.Composer.ToLower().Contains(kw)) ||
                    (v.Label != null && v.Label.ToLower().Contains(kw)));
            }

            if (!string.IsNullOrWhiteSpace(status) && !string.Equals(status, "All", StringComparison.OrdinalIgnoreCase))
            {
                query = query.Where(v => v.Status == status);
            }

            if (genreId.HasValue && genreId.Value > 0)
            {
                query = query.Where(v => v.GenreId == genreId.Value);
            }

            if (typeId.HasValue && typeId.Value > 0)
            {
                query = query.Where(v => v.TypeId == typeId.Value);
            }

            int totalItems = await query.CountAsync();

            var items = await query
                .OrderByDescending(v => v.CreatedAt)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            var genres = await _db.MusicGenres.OrderBy(g => g.SortOrder).ToListAsync();
            var vinylTypes = await _db.MusicVinylTypes.OrderBy(t => t.SortOrder).ToListAsync();

            var vm = new SellerCatalogVM
            {
                Items = items,
                TotalItems = totalItems,
                PageIndex = page,
                PageSize = pageSize,
                SearchTerm = q,
                StatusFilter = status,
                GenreId = genreId,
                TypeId = typeId,
                Genres = genres,
                VinylTypes = vinylTypes
            };

            return View(vm);
        }

        // GET: Get Single Vinyl Details (for Modal Editing)
        [HttpGet]
        public async Task<IActionResult> GetVinyl(long id)
        {
            var seller = await _userManager.GetUserAsync(User);
            if (seller == null) return Challenge();

            var vinyl = await _db.MusicVinyls
                .FirstOrDefaultAsync(v => v.Id == id && v.SellerId == seller.Id);

            if (vinyl == null)
            {
                return Json(new { success = false, message = "Vinyl not found or unauthorized." });
            }

            return Json(new
            {
                success = true,
                vinyl = new
                {
                    id = vinyl.Id,
                    title = vinyl.Title,
                    price = vinyl.Price,
                    stock = vinyl.Stock,
                    originLocation = vinyl.OriginLocation ?? "London, UK",
                    composer = vinyl.Composer,
                    label = vinyl.Label,
                    property = vinyl.Property,
                    artist = vinyl.Artist,
                    typeId = vinyl.TypeId,
                    genreId = vinyl.GenreId,
                    specialEditionTag = vinyl.SpecialEditionTag,
                    description = TextSanitizer.StripHtml(vinyl.Description),
                    coverImage = vinyl.CoverImage,
                    detailImages = TextSanitizer.FormatDetailImagesToLines(vinyl.DetailImages),
                    previewAudioUrl = vinyl.PreviewAudioUrl,
                    tracklist = vinyl.Tracklist,
                    status = vinyl.Status,
                    auditStatus = vinyl.AuditStatus,
                    auditReason = vinyl.AuditReason
                }
            });
        }

        // POST: Create or Update Vinyl
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SaveVinyl(SellerCreateEditVinylVM model)
        {
            var seller = await _userManager.GetUserAsync(User);
            if (seller == null) return Challenge();

            if (string.IsNullOrWhiteSpace(seller.ShopName))
            {
                return Json(new { success = false, message = "Please configure your Shop / Storefront Name in your Profile before listing vinyl pressings." });
            }

            // De-code & Sanitize inputs (remove all HTML tags and normalize image URLs to JSON)
            model.Description = TextSanitizer.StripHtml(model.Description);
            model.DetailImages = TextSanitizer.NormalizeDetailImagesToJson(model.DetailImages);

            if (!ModelState.IsValid)
            {
                var errors = string.Join("; ", ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage));
                return Json(new { success = false, message = errors });
            }

            if (model.Id > 0)
            {
                // Update Existing Vinyl
                var existing = await _db.MusicVinyls.FirstOrDefaultAsync(v => v.Id == model.Id && v.SellerId == seller.Id);
                if (existing == null)
                {
                    return Json(new { success = false, message = "Listing not found or unauthorized." });
                }

                existing.Title = model.Title.Trim();
                existing.Price = model.Price;
                existing.Stock = model.Stock;
                existing.OriginLocation = string.IsNullOrWhiteSpace(model.OriginLocation) ? "London, UK" : model.OriginLocation.Trim();
                existing.Composer = model.Composer?.Trim();
                existing.Label = model.Label?.Trim();
                existing.Property = model.Property?.Trim();
                existing.Artist = model.Artist?.Trim();
                existing.TypeId = model.TypeId;
                existing.GenreId = model.GenreId;
                existing.SpecialEditionTag = model.SpecialEditionTag?.Trim();
                existing.Description = model.Description;
                existing.CoverImage = model.CoverImage?.Trim();
                existing.DetailImages = model.DetailImages?.Trim();
                existing.PreviewAudioUrl = model.PreviewAudioUrl?.Trim();
                existing.Tracklist = model.Tracklist;
                existing.Status = model.Status;

                // If content was modified, re-submit for audit if it was rejected
                if (existing.AuditStatus == SD.Audit_Rejected)
                {
                    existing.AuditStatus = SD.Audit_Pending;
                    existing.AuditReason = null;
                }

                await _db.SaveChangesAsync();
                _logger.LogInformation("Seller {SellerId} updated vinyl #{VinylId} - {Title}", seller.Id, existing.Id, existing.Title);

                return Json(new { success = true, message = $"Listing '{existing.Title}' updated successfully." });
            }
            else
            {
                // Create New Vinyl
                var newVinyl = new MusicVinyl
                {
                    SellerId = seller.Id,
                    Title = model.Title.Trim(),
                    Price = model.Price,
                    Stock = model.Stock,
                    OriginLocation = string.IsNullOrWhiteSpace(model.OriginLocation) ? "London, UK" : model.OriginLocation.Trim(),
                    Composer = model.Composer?.Trim(),
                    Label = model.Label?.Trim(),
                    Property = model.Property?.Trim(),
                    Artist = model.Artist?.Trim(),
                    TypeId = model.TypeId,
                    GenreId = model.GenreId,
                    SpecialEditionTag = model.SpecialEditionTag?.Trim(),
                    Description = model.Description,
                    CoverImage = string.IsNullOrWhiteSpace(model.CoverImage) ? "/images/popfetti-logo.png" : model.CoverImage.Trim(),
                    DetailImages = model.DetailImages?.Trim(),
                    PreviewAudioUrl = model.PreviewAudioUrl?.Trim(),
                    Tracklist = model.Tracklist,
                    Status = model.Status,
                    AuditStatus = SD.Audit_Pending, // Submits to Admin audit queue
                    CreatedAt = DateTime.UtcNow
                };

                _db.MusicVinyls.Add(newVinyl);
                await _db.SaveChangesAsync();
                _logger.LogInformation("Seller {SellerId} created new vinyl #{VinylId} - {Title}", seller.Id, newVinyl.Id, newVinyl.Title);

                return Json(new { success = true, message = $"New vinyl '{newVinyl.Title}' created and submitted to review pipeline." });
            }
        }

        // POST: Toggle Status (Active <-> Draft <-> Archived)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ToggleVinylStatus(long id, string status)
        {
            var seller = await _userManager.GetUserAsync(User);
            if (seller == null) return Challenge();

            var vinyl = await _db.MusicVinyls.FirstOrDefaultAsync(v => v.Id == id && v.SellerId == seller.Id);
            if (vinyl == null)
            {
                return Json(new { success = false, message = "Vinyl not found or unauthorized." });
            }

            vinyl.Status = status;
            await _db.SaveChangesAsync();

            return Json(new { success = true, message = $"Status for '{vinyl.Title}' updated to {status}." });
        }

        // POST: Delete Vinyl
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteVinyl(long id)
        {
            var seller = await _userManager.GetUserAsync(User);
            if (seller == null) return Challenge();

            var vinyl = await _db.MusicVinyls.FirstOrDefaultAsync(v => v.Id == id && v.SellerId == seller.Id);
            if (vinyl == null)
            {
                return Json(new { success = false, message = "Vinyl not found or unauthorized." });
            }

            // Check if vinyl has orders
            bool hasOrders = await _db.OrderItems.AnyAsync(oi => oi.VinylId == id);
            if (hasOrders)
            {
                // Soft archive instead of hard delete to preserve historical receipts
                vinyl.Status = SD.Status_Archived;
                await _db.SaveChangesAsync();
                return Json(new { success = true, message = $"Vinyl '{vinyl.Title}' has order history; archived safely instead of deleting." });
            }

            _db.MusicVinyls.Remove(vinyl);
            await _db.SaveChangesAsync();

            return Json(new { success = true, message = $"Vinyl '{vinyl.Title}' removed from catalog." });
        }

        // =========================================================================
        // 3. ORDER FULFILLMENT MANAGEMENT (/Seller/Fulfillment)
        // =========================================================================
        [HttpGet]
        public async Task<IActionResult> Fulfillment(
            string? q = null,
            string status = "All",
            int page = 1,
            int pageSize = 8)
        {
            var seller = await _userManager.GetUserAsync(User);
            if (seller == null) return Challenge();
            string sellerId = seller.Id;
            ViewBag.SellerShopName = seller.ShopName ?? "";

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

            var vm = new SellerFulfillmentVM
            {
                Orders = orders,
                TotalOrders = totalOrders,
                PageIndex = page,
                PageSize = pageSize,
                SearchTerm = q,
                StatusFilter = status
            };

            return View(vm);
        }

        // POST: Dispatch Order (Shipment Fulfillment)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DispatchOrder(DispatchOrderRequest request)
        {
            var seller = await _userManager.GetUserAsync(User);
            if (seller == null) return Challenge();

            if (string.IsNullOrWhiteSpace(request.Carrier) || string.IsNullOrWhiteSpace(request.TrackingNumber))
            {
                return Json(new { success = false, message = "Carrier and tracking number are mandatory." });
            }

            var order = await _db.Orders
                .FirstOrDefaultAsync(o => o.Id == request.OrderId && (o.SellerId == seller.Id || o.OrderItems.Any(oi => oi.SellerId == seller.Id)));

            if (order == null)
            {
                return Json(new { success = false, message = "Order not found or unauthorized." });
            }

            // Idempotent check: if already dispatched or completed, return success cleanly
            if (order.Status == SD.Order_Shipped || order.Status == SD.Order_Completed)
            {
                return Json(new
                {
                    success = true,
                    message = $"Order #{order.OrderNo} is already marked as dispatched.",
                    shippedAt = order.ShipTime?.ToString("yyyy-MM-dd HH:mm")
                });
            }

            order.Carrier = request.Carrier.Trim();
            order.TrackingNumber = request.TrackingNumber.Trim();
            order.ShipTime = DateTime.UtcNow;
            order.Status = SD.Order_Shipped;

            await _db.SaveChangesAsync();
            _logger.LogInformation("Seller {SellerId} dispatched Order #{OrderNo} with {Carrier} ({Tracking})",
                seller.Id, order.OrderNo, order.Carrier, order.TrackingNumber);

            return Json(new
            {
                success = true,
                message = $"Order #{order.OrderNo} dispatched successfully via {order.Carrier}.",
                shippedAt = order.ShipTime?.ToString("yyyy-MM-dd HH:mm")
            });
        }
    }
}
