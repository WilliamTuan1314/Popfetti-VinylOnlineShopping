using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Popfetti.DataAccess.Repository.IRepository;
using Popfetti.Models;
using Popfetti.Models.ViewModels;
using Popfetti.web.Models;

namespace Popfetti.web.Controllers
{
    public class HomeController : Controller
    {
        private readonly ILogger<HomeController> _logger;
        private readonly IUnitOfWork _unitOfWork;

        public HomeController(ILogger<HomeController> logger, IUnitOfWork unitOfWork)
        {
            _logger = logger;
            _unitOfWork = unitOfWork;
        }

        // 1. Homepage Dedicated Layout (Home/Index.cshtml)
        public IActionResult Index()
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

            // Middle spotlight feature: deterministically rotate a vinyl from Vinyl Essentials once a week (every 7 days)
            long currentDay = (long)(DateTime.UtcNow.Date - DateTime.UnixEpoch).TotalDays;
            int weekCycle = (int)(currentDay / 7); // 7-day fixed rotation cycle
            var weeklyRng = new Random(weekCycle);
            var spotlightVinyl = essentialsPool.Count > 0
                ? essentialsPool[weeklyRng.Next(essentialsPool.Count)]
                : allVinyls.FirstOrDefault();

            // New Releases: Option B - deterministic random rotation based on a 2-day cycle
            // Automatically selects 4 items every 2 days from the top 24 active approved releases using the current day as seed
            var newReleasesCandidatePool = allVinyls
                .OrderByDescending(v => v.PublishTime ?? v.CreatedAt)
                .ThenBy(v => v.Id)
                .Take(24)
                .ToList();

            int rotationCycle = (int)(currentDay / 2); // 2-day fixed rotation cycle
            var rng = new Random(rotationCycle);

            var newReleases = newReleasesCandidatePool
                .OrderBy(_ => rng.Next())
                .Take(4)
                .ToList();

            // Vinyl Essentials: strictly aligned with Mondo Record Shop's homepage carousel sequence of 10 essential records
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

            var vm = new HomeVM
            {
                SpotlightBanner = banner,
                SpotlightVinyl = spotlightVinyl,
                NewReleases = newReleases,
                Essentials = essentials,
                TypeCounts = typeCounts,
                TotalVinylCount = allVinyls.Count
            };

            return View(vm);
        }

        // 2. Core Subpage Template (All Music / New Releases / Vinyl Essentials / Studio Albums / EPs / Singles / Distributed Titles)
        public IActionResult Collection(
            string category = "all-music",
            string? stockStatus = null,
            int? typeId = null,
            int? genreId = null,
            string? artist = null,
            string? composer = null,
            string? property = null,
            string? label = null,
            string? q = null,
            string sortBy = "featured",
            int page = 1)
        {
            var normalizedCat = (category ?? "all-music").Trim().ToLowerInvariant();

            var allVinyls = _unitOfWork.MusicVinyl
                .GetAll(v => v.Status == "Active" && v.AuditStatus == "Approved", includeProperties: "VinylType,Genre,Seller")
                .ToList();

            var allTypes = _unitOfWork.MusicVinylType.GetAll().OrderBy(t => t.SortOrder).ToList();
            var allGenres = _unitOfWork.MusicGenre.GetAll().OrderBy(g => g.SortOrder).ThenBy(g => g.Id).ToList();

            // Build subpage header hero banner text and dataset (replicating Mondo subpage artwork banners)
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

            // Calculate facet counts for filter dimensions based on current category scope and database records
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

            // Apply multi-facet combination filters and keyword search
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

            // Apply 8 standard sorting options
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
                _ => filtered.OrderBy(v => v.Id) // Featured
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

            var vm = new CollectionVM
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

            return View(vm);
        }

        // 3. Product Details Page (Home/Details.cshtml)
        public IActionResult Details(long id)
        {
            var vinyl = _unitOfWork.MusicVinyl.Get(
                v => v.Id == id,
                includeProperties: "VinylType,Genre,Seller");

            if (vinyl == null)
            {
                return RedirectToAction(nameof(Collection), new { category = "all-music" });
            }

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

            var vm = new ProductDetailVM
            {
                Vinyl = vinyl,
                GalleryImages = gallery,
                Tags = VinylImageHelper.GetTagList(vinyl),
                Reviews = reviews,
                AverageRating = avgRating,
                TotalReviews = reviews.Count,
                RelatedVinyls = related
            };

            return View(vm);
        }

        // 4. Auxiliary & Compliance Pages (Order Status / FAQ / Shipping / Contact / Privacy / Terms / AccountPortal)
        public IActionResult OrderStatus(string? orderNo = null)
        {
            return RedirectToAction("MyOrders", "Account");
        }

        public IActionResult AccountPortal(string mode = "login")
        {
            ViewBag.Mode = mode;
            return View();
        }

        public IActionResult Faq() => View();
        public IActionResult Shipping() => View();
        public IActionResult Contact() => View();
        public IActionResult Privacy() => View();
        public IActionResult Terms() => View();

        public IActionResult Addresses() => RedirectToAction("Addresses", "Account");
        public IActionResult SellerCenter() => RedirectToAction("Dashboard", "Seller");
        public IActionResult AdminCenter() => RedirectToAction("Dashboard", "Admin");

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}
