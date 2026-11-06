// Author: Jinhao Liu (Merchant Portal & Inventory Specialist
using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Popfetti.DataAccess.Data;
using Popfetti.DataAccess.Repository.IRepository;
using Popfetti.Models;
using Popfetti.Models.ViewModels;
using Popfetti.Services.Interfaces;
using Popfetti.Utility;
// Author: MengZe Yan (Storefront UI & Catalog Specialist)
namespace Popfetti.Services.Implementations
{
    public class VinylService : IVinylService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly ApplicationDbContext _db;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly ILogger<VinylService> _logger;

        public VinylService(
            IUnitOfWork unitOfWork,
            ApplicationDbContext db,
            UserManager<ApplicationUser> userManager,
            ILogger<VinylService> logger)
        {
            _unitOfWork = unitOfWork;
            _db = db;
            _userManager = userManager;
            _logger = logger;
        }

        public HomeVM GetHomeViewModel()
        {
            var allVinyls = _unitOfWork.MusicVinyl
                .GetAll(v => v.Status == "Active" && v.AuditStatus == "Approved", includeProperties: "VinylType,Genre,Seller")
                .ToList();

            var banner = _unitOfWork.SysBanner
                .GetAll(b => b.IsActive, includeProperties: "Vinyl")
                .OrderByDescending(b => b.Id)
                .FirstOrDefault();

            // Vinyl Essentials candidate pool (collector-grade vinyl tagged with Essential)
            var essentialsPool = allVinyls
                .Where(v => !string.IsNullOrWhiteSpace(v.SpecialEditionTag) &&
                            v.SpecialEditionTag.Contains("Essential", StringComparison.OrdinalIgnoreCase))
                .OrderBy(v => v.Id)
                .ToList();

            if (essentialsPool.Count == 0)
            {
                essentialsPool = allVinyls.Take(14).ToList();
            }

            // Middle spotlight feature: rotate a vinyl from Vinyl Essentials once a week (every 7 days)
            long currentDay = (long)(DateTime.UtcNow.Date - DateTime.UnixEpoch).TotalDays;
            int weekCycle = (int)(currentDay / 7);
            var weeklyRng = new Random(weekCycle);
            var spotlightVinyl = essentialsPool.Count > 0
                ? essentialsPool[weeklyRng.Next(essentialsPool.Count)]
                : allVinyls.FirstOrDefault();

            // New Releases: deterministic random rotation based on a 2-day cycle
            var newReleasesCandidatePool = allVinyls
                .OrderByDescending(v => v.PublishTime ?? v.CreatedAt)
                .ThenBy(v => v.Id)
                .Take(24)
                .ToList();

            int rotationCycle = (int)(currentDay / 2);
            var rng = new Random(rotationCycle);

            var newReleases = newReleasesCandidatePool
                .OrderBy(_ => rng.Next())
                .Take(4)
                .ToList();

            // Vinyl Essentials: strictly aligned with Mondo Record Shop's carousel sequence
            int[] mondoHomepageEssentialIds = { 2, 32, 1, 174, 18, 21, 46, 48, 163, 143 };
            var essentials = mondoHomepageEssentialIds
                .Select(id => allVinyls.FirstOrDefault(v => v.Id == id))
                .Where(v => v != null)
                .Cast<MusicVinyl>()
                .ToList();

            if (essentials.Count == 0)
            {
                essentials = allVinyls
                    .Where(v => !string.IsNullOrWhiteSpace(v.SpecialEditionTag) &&
                                v.SpecialEditionTag.Contains("Essential", StringComparison.OrdinalIgnoreCase))
                    .OrderBy(v => v.Id)
                    .Take(10)
                    .ToList();
            }

            var typeCounts = allVinyls
                .GroupBy(v => v.TypeId)
                .ToDictionary(g => g.Key, g => g.Count());

            return new HomeVM
            {
                SpotlightBanner = banner,
                SpotlightVinyl = spotlightVinyl,
                NewReleases = newReleases,
                Essentials = essentials,
                TypeCounts = typeCounts,
                TotalVinylCount = allVinyls.Count
            };
        }

        public CollectionVM GetCollectionViewModel(
            string category,
            string? stockStatus,
            int? typeId,
            int? genreId,
            string? artist,
            string? composer,
            string? property,
            string? label,
            string? q,
            string sortBy,
            int page)
        {
            var normalizedCat = (category ?? "all-music").Trim().ToLowerInvariant();

            var allVinyls = _unitOfWork.MusicVinyl
                .GetAll(v => v.Status == "Active" && v.AuditStatus == "Approved", includeProperties: "VinylType,Genre,Seller")
                .ToList();

            var allTypes = _unitOfWork.MusicVinylType.GetAll().OrderBy(t => t.SortOrder).ToList();
            var allGenres = _unitOfWork.MusicGenre.GetAll().OrderBy(g => g.SortOrder).ThenBy(g => g.Id).ToList();

            string title = "ALL MUSIC";
            string eyebrow = "POPFETTI RECORD SHOP";
            string subtitle = "Explore our complete archive of heavyweight soundtracks, studio albums, EPs, and exclusive colored vinyl pressings.";
            string headerImg = "https://mondoshop.com/cdn/shop/collections/NewSite_Headers_0000_Music_1920x640_crop_center.progressive.jpg?v=1700095470";

            IEnumerable<MusicVinyl> baseScope = allVinyls;

            switch (normalizedCat)
            {
                case "new-releases":
                    title = "NEW RELEASES";
                    eyebrow = "SHOP THE LATEST DROPS";
                    subtitle = "Fresh off the pressing plant. Discover our latest limited-edition vinyl releases and newly announced pre-orders.";
                    headerImg = "https://mondoshop.com/cdn/shop/files/Record_Shop_Homepage-Hero_1920x1080_1_1920x640_crop_center.progressive.jpg?v=1619629172";
                    var recentCutoff = DateTime.UtcNow.AddDays(-5);
                    var recentItems = allVinyls.Where(v => (v.PublishTime ?? v.CreatedAt) >= recentCutoff).ToList();
                    baseScope = recentItems.Count >= 10
                        ? recentItems
                        : allVinyls.OrderByDescending(v => v.PublishTime ?? v.CreatedAt).Take(16).ToList();
                    if (sortBy == "featured") sortBy = "date-desc";
                    break;

                case "vinyl-essentials":
                case "essentials":
                    normalizedCat = "vinyl-essentials";
                    title = "VINYL ESSENTIALS";
                    eyebrow = "DEFINITIVE SOUNDTRACK ARCHIVE";
                    subtitle = "Must-own cinema, video game, and anime masterworks pressed on audiophile-grade collector vinyl.";
                    headerImg = "https://mondoshop.com/cdn/shop/collections/MONDO_Vinyl_FreeShip_Collection-Page-Header_1920x480_Blockbusters_1920x640_crop_center.progressive.jpg?v=1604904098";
                    baseScope = allVinyls.Where(v =>
                        !string.IsNullOrWhiteSpace(v.SpecialEditionTag) &&
                        v.SpecialEditionTag.Contains("Essential", StringComparison.OrdinalIgnoreCase));
                    break;

                case "albums":
                    title = "STUDIO ALBUMS";
                    eyebrow = "EXCLUSIVE COLORED VINYL & LPS";
                    subtitle = "Making sure your deck looks good and sounds great. Deluxe gatefold LPs, 2XLP sets, and multi-disc collector box sets.";
                    headerImg = "https://mondoshop.com/cdn/shop/collections/Exclusive_Colors_Header_50-50_1920x640_crop_center.progressive.png.jpg?v=1709195046";
                    typeId = 1;
                    baseScope = allVinyls.Where(v => v.TypeId == 1);
                    break;

                case "eps":
                    title = "EPS & COLLECTIBLES";
                    eyebrow = "10-INCH & MINI ALBUMS";
                    subtitle = "Discover the best special 10-inch pressings, mini-albums, and collectible records from around the world.";
                    headerImg = "https://mondoshop.com/cdn/shop/collections/Distributed-Titles_Header_50-50_1920x640_crop_center.progressive.png.jpg?v=1619571600";
                    typeId = 2;
                    baseScope = allVinyls.Where(v => v.TypeId == 2);
                    break;

                case "singles":
                    title = "SINGLES & REMIXES";
                    eyebrow = "7-INCH & STAFF PICKS";
                    subtitle = "Hand-selected 7-inch vinyl singles, B-side remixes, and exclusive cuts. Trust us: they're good.";
                    headerImg = "https://mondoshop.com/cdn/shop/collections/CollectionHeader_NonSoundtrack_1200x600_d5660eeb-a67b-4b2c-8e47-78cd89ad3dd0_1920x640_crop_center.progressive.jpg?v=1681491045";
                    typeId = 3;
                    baseScope = allVinyls.Where(v => v.TypeId == 3);
                    break;
            }

            var scopedList = baseScope.ToList();

            int inStockCount = scopedList.Count(v => v.Stock > 0);
            int soldOutCount = scopedList.Count(v => v.Stock <= 0);

            var typeFacets = allTypes.Select(t => new FacetOption<int>
            {
                Value = t.Id,
                Label = t.TypeName,
                Count = scopedList.Count(v => v.TypeId == t.Id),
                IsSelected = typeId == t.Id
            }).ToList();

            var genreFacets = allGenres.Select(g => new FacetOption<int>
            {
                Value = g.Id,
                Label = g.GenreName,
                Count = scopedList.Count(v => v.GenreId == g.Id),
                IsSelected = genreId == g.Id
            }).Where(f => f.Count > 0 || f.IsSelected).ToList();

            var artistFacets = scopedList
                .Where(v => !string.IsNullOrWhiteSpace(v.Artist))
                .GroupBy(v => v.Artist!.Trim())
                .Select(g => new FacetOption<string>
                {
                    Value = g.Key,
                    Label = g.Key,
                    Count = g.Count(),
                    IsSelected = string.Equals(artist?.Trim(), g.Key, StringComparison.OrdinalIgnoreCase)
                })
                .OrderByDescending(f => f.Count)
                .ThenBy(f => f.Label)
                .Take(18)
                .ToList();

            var composerFacets = scopedList
                .Where(v => !string.IsNullOrWhiteSpace(v.Composer))
                .GroupBy(v => v.Composer!.Trim())
                .Select(g => new FacetOption<string>
                {
                    Value = g.Key,
                    Label = g.Key,
                    Count = g.Count(),
                    IsSelected = string.Equals(composer?.Trim(), g.Key, StringComparison.OrdinalIgnoreCase)
                })
                .OrderByDescending(f => f.Count)
                .ThenBy(f => f.Label)
                .Take(18)
                .ToList();

            var propertyFacets = scopedList
                .Where(v => !string.IsNullOrWhiteSpace(v.Property))
                .GroupBy(v => v.Property!.Trim())
                .Select(g => new FacetOption<string>
                {
                    Value = g.Key,
                    Label = g.Key,
                    Count = g.Count(),
                    IsSelected = string.Equals(property?.Trim(), g.Key, StringComparison.OrdinalIgnoreCase)
                })
                .OrderByDescending(f => f.Count)
                .ThenBy(f => f.Label)
                .Take(18)
                .ToList();

            var labelFacets = scopedList
                .Where(v => !string.IsNullOrWhiteSpace(v.Label))
                .GroupBy(v => v.Label!.Trim())
                .Select(g => new FacetOption<string>
                {
                    Value = g.Key,
                    Label = g.Key,
                    Count = g.Count(),
                    IsSelected = string.Equals(label?.Trim(), g.Key, StringComparison.OrdinalIgnoreCase)
                })
                .OrderByDescending(f => f.Count)
                .ThenBy(f => f.Label)
                .Take(15)
                .ToList();

            IEnumerable<MusicVinyl> filtered = scopedList;

            if (!string.IsNullOrWhiteSpace(stockStatus))
            {
                if (stockStatus.Equals("in-stock", StringComparison.OrdinalIgnoreCase))
                    filtered = filtered.Where(v => v.Stock > 0);
                else if (stockStatus.Equals("sold-out", StringComparison.OrdinalIgnoreCase))
                    filtered = filtered.Where(v => v.Stock <= 0);
            }

            if (typeId.HasValue)
            {
                filtered = filtered.Where(v => v.TypeId == typeId.Value);
            }

            if (genreId.HasValue)
            {
                filtered = filtered.Where(v => v.GenreId == genreId.Value);
            }

            if (!string.IsNullOrWhiteSpace(artist))
            {
                filtered = filtered.Where(v => !string.IsNullOrWhiteSpace(v.Artist) &&
                                               string.Equals(v.Artist.Trim(), artist.Trim(), StringComparison.OrdinalIgnoreCase));
            }

            if (!string.IsNullOrWhiteSpace(composer))
            {
                filtered = filtered.Where(v => !string.IsNullOrWhiteSpace(v.Composer) &&
                                               string.Equals(v.Composer.Trim(), composer.Trim(), StringComparison.OrdinalIgnoreCase));
            }

            if (!string.IsNullOrWhiteSpace(property))
            {
                filtered = filtered.Where(v => !string.IsNullOrWhiteSpace(v.Property) &&
                                               string.Equals(v.Property.Trim(), property.Trim(), StringComparison.OrdinalIgnoreCase));
            }

            if (!string.IsNullOrWhiteSpace(label))
            {
                filtered = filtered.Where(v => !string.IsNullOrWhiteSpace(v.Label) &&
                                               string.Equals(v.Label.Trim(), label.Trim(), StringComparison.OrdinalIgnoreCase));
            }

            if (!string.IsNullOrWhiteSpace(q))
            {
                var kw = q.Trim();
                filtered = filtered.Where(v =>
                    v.Title.Contains(kw, StringComparison.OrdinalIgnoreCase) ||
                    (!string.IsNullOrWhiteSpace(v.Composer) && v.Composer.Contains(kw, StringComparison.OrdinalIgnoreCase)) ||
                    (!string.IsNullOrWhiteSpace(v.Artist) && v.Artist.Contains(kw, StringComparison.OrdinalIgnoreCase)) ||
                    (!string.IsNullOrWhiteSpace(v.Property) && v.Property.Contains(kw, StringComparison.OrdinalIgnoreCase)) ||
                    (!string.IsNullOrWhiteSpace(v.Label) && v.Label.Contains(kw, StringComparison.OrdinalIgnoreCase)) ||
                    (!string.IsNullOrWhiteSpace(v.SpecialEditionTag) && v.SpecialEditionTag.Contains(kw, StringComparison.OrdinalIgnoreCase)));
            }

            var normalizedSort = (sortBy ?? "featured").Trim().ToLowerInvariant();
            filtered = normalizedSort switch
            {
                "date-desc" => filtered.OrderByDescending(v => v.PublishTime ?? v.CreatedAt).ThenBy(v => v.Id),
                "date-asc" => filtered.OrderBy(v => v.PublishTime ?? v.CreatedAt).ThenBy(v => v.Id),
                "price-asc" => filtered.OrderBy(v => v.Price).ThenBy(v => v.Title),
                "price-desc" => filtered.OrderByDescending(v => v.Price).ThenBy(v => v.Title),
                "title-asc" => filtered.OrderBy(v => v.Title),
                "title-desc" => filtered.OrderByDescending(v => v.Title),
                "best-selling" => filtered.OrderBy(v => v.Id <= 15 ? 0 : 1).ThenBy(v => v.Stock).ThenBy(v => v.Id),
                _ => filtered.OrderBy(v => v.Id)
            };

            var filteredList = filtered.ToList();
            int pageSize = 24;
            int totalMatching = filteredList.Count;
            int totalPages = Math.Max(1, (int)Math.Ceiling((double)totalMatching / pageSize));
            page = Math.Clamp(page, 1, totalPages);

            var pagedProducts = filteredList
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToList();

            return new CollectionVM
            {
                CollectionSlug = normalizedCat,
                CollectionTitle = title,
                CollectionEyebrow = eyebrow,
                CollectionSubtitle = subtitle,
                HeaderImageUrl = headerImg,
                Products = pagedProducts,
                TotalMatchingCount = totalMatching,
                CurrentPage = page,
                PageSize = pageSize,
                StockStatus = stockStatus,
                TypeId = typeId,
                GenreId = genreId,
                Artist = artist,
                Composer = composer,
                Property = property,
                Label = label,
                SearchKeyword = q,
                SortBy = normalizedSort,
                InStockCount = inStockCount,
                SoldOutCount = soldOutCount,
                TypeFacets = typeFacets,
                GenreFacets = genreFacets,
                ArtistFacets = artistFacets,
                ComposerFacets = composerFacets,
                PropertyFacets = propertyFacets,
                LabelFacets = labelFacets
            };
        }

        public ProductDetailVM? GetVinylDetails(long id)
        {
            var vinyl = _unitOfWork.MusicVinyl.Get(
                v => v.Id == id,
                includeProperties: "VinylType,Genre,Seller");

            if (vinyl == null) return null;

            var gallery = VinylImageHelper.GetGalleryImages(vinyl);
            if (gallery.Count == 0)
            {
                gallery.Add(VinylImageHelper.GetPrimaryImage(vinyl));
            }

            var reviews = _unitOfWork.Review
                .GetAll(r => r.VinylId == id, includeProperties: "User")
                .OrderByDescending(r => r.CreatedAt)
                .ToList();

            double avgRating = reviews.Count > 0 ? Math.Round(reviews.Average(r => r.Rating), 1) : 5.0;

            var related = _unitOfWork.MusicVinyl
                .GetAll(v => v.Id != id && v.Status == "Active" && (v.GenreId == vinyl.GenreId || v.TypeId == vinyl.TypeId),
                        includeProperties: "VinylType,Genre")
                .OrderBy(v => v.GenreId == vinyl.GenreId ? 0 : 1)
                .ThenBy(v => v.Id)
                .Take(4)
                .ToList();

            return new ProductDetailVM
            {
                Vinyl = vinyl,
                GalleryImages = gallery,
                Tags = VinylImageHelper.GetTagList(vinyl),
                Reviews = reviews,
                AverageRating = avgRating,
                TotalReviews = reviews.Count,
                RelatedVinyls = related
            };
        }

        public async Task<SellerDashboardVM> GetSellerDashboardAsync(ClaimsPrincipal sellerPrincipal)
        {
            var seller = await _userManager.GetUserAsync(sellerPrincipal);
            if (seller == null) return new SellerDashboardVM();
            string sellerId = seller.Id;

            var now = DateTime.UtcNow;
            var todayUtc = now.Date;

            var activeListingsCount = await _db.MusicVinyls
                .CountAsync(v => v.SellerId == sellerId && v.Status == SD.Status_Active && v.AuditStatus == SD.Audit_Approved);

            var pendingShipmentsCount = await _db.Orders
                .Where(o => (o.Status == SD.Order_PendingShipment || o.Status == "Paid") &&
                            o.OrderItems.Any(oi => oi.SellerId == sellerId))
                .CountAsync();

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

                dailyRevenue.Add(dayItems.Sum(oi => oi.Subtotal));
                dailyUnits.Add(dayItems.Sum(oi => oi.Quantity));
            }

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

            return new SellerDashboardVM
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
        }

        public async Task<SellerCatalogVM> GetSellerCatalogAsync(
            ClaimsPrincipal sellerPrincipal,
            string? q,
            string status,
            int? genreId,
            int? typeId,
            int page,
            int pageSize)
        {
            var seller = await _userManager.GetUserAsync(sellerPrincipal);
            if (seller == null) return new SellerCatalogVM();
            string sellerId = seller.Id;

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

            return new SellerCatalogVM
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
        }

        public async Task<object> GetVinylForEditAsync(ClaimsPrincipal sellerPrincipal, long id)
        {
            var seller = await _userManager.GetUserAsync(sellerPrincipal);
            if (seller == null) return new { success = false, message = "Unauthorized" };

            var vinyl = await _db.MusicVinyls
                .FirstOrDefaultAsync(v => v.Id == id && v.SellerId == seller.Id);

            if (vinyl == null)
            {
                return new { success = false, message = "Vinyl not found or unauthorized." };
            }

            return new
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
                    tracklist = vinyl.Tracklist,
                    status = vinyl.Status,
                    auditStatus = vinyl.AuditStatus,
                    auditReason = vinyl.AuditReason
                }
            };
        }

        public async Task<object> SaveVinylAsync(ClaimsPrincipal sellerPrincipal, SellerCreateEditVinylVM model)
        {
            var seller = await _userManager.GetUserAsync(sellerPrincipal);
            if (seller == null) return new { success = false, message = "Unauthorized" };

            if (string.IsNullOrWhiteSpace(seller.ShopName))
            {
                return new { success = false, message = "Please configure your Shop / Storefront Name in your Profile before listing vinyl pressings." };
            }

            model.Description = TextSanitizer.StripHtml(model.Description);
            model.DetailImages = TextSanitizer.NormalizeDetailImagesToJson(model.DetailImages);

            if (model.Id > 0)
            {
                var existing = await _db.MusicVinyls.FirstOrDefaultAsync(v => v.Id == model.Id && v.SellerId == seller.Id);
                if (existing == null)
                {
                    return new { success = false, message = "Listing not found or unauthorized." };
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
                existing.Tracklist = model.Tracklist;
                existing.Status = model.Status;

                if (existing.AuditStatus == SD.Audit_Rejected)
                {
                    existing.AuditStatus = SD.Audit_Pending;
                    existing.AuditReason = null;
                }

                await _db.SaveChangesAsync();
                _logger.LogInformation("Seller {SellerId} updated vinyl #{VinylId} - {Title}", seller.Id, existing.Id, existing.Title);

                return new { success = true, message = $"Listing '{existing.Title}' updated successfully." };
            }
            else
            {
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
                    Tracklist = model.Tracklist,
                    Status = model.Status,
                    AuditStatus = SD.Audit_Pending,
                    CreatedAt = DateTime.UtcNow
                };

                _db.MusicVinyls.Add(newVinyl);
                await _db.SaveChangesAsync();
                _logger.LogInformation("Seller {SellerId} created new vinyl #{VinylId} - {Title}", seller.Id, newVinyl.Id, newVinyl.Title);

                return new { success = true, message = $"New vinyl '{newVinyl.Title}' created and submitted to review pipeline." };
            }
        }

        public async Task<object> ToggleVinylStatusAsync(ClaimsPrincipal sellerPrincipal, long id, string status)
        {
            var seller = await _userManager.GetUserAsync(sellerPrincipal);
            if (seller == null) return new { success = false, message = "Unauthorized" };

            var vinyl = await _db.MusicVinyls.FirstOrDefaultAsync(v => v.Id == id && v.SellerId == seller.Id);
            if (vinyl == null)
            {
                return new { success = false, message = "Vinyl not found or unauthorized." };
            }

            vinyl.Status = status;
            await _db.SaveChangesAsync();

            return new { success = true, message = $"Status for '{vinyl.Title}' updated to {status}." };
        }

        public async Task<object> DeleteVinylAsync(ClaimsPrincipal sellerPrincipal, long id)
        {
            var seller = await _userManager.GetUserAsync(sellerPrincipal);
            if (seller == null) return new { success = false, message = "Unauthorized" };

            var vinyl = await _db.MusicVinyls.FirstOrDefaultAsync(v => v.Id == id && v.SellerId == seller.Id);
            if (vinyl == null)
            {
                return new { success = false, message = "Vinyl not found or unauthorized." };
            }

            bool hasOrders = await _db.OrderItems.AnyAsync(oi => oi.VinylId == id);
            if (hasOrders)
            {
                vinyl.Status = SD.Status_Archived;
                await _db.SaveChangesAsync();
                return new { success = true, message = $"Vinyl '{vinyl.Title}' has order history; archived safely instead of deleting." };
            }

            _db.MusicVinyls.Remove(vinyl);
            await _db.SaveChangesAsync();

            return new { success = true, message = $"Vinyl '{vinyl.Title}' has been permanently deleted." };
        }
    }
}
