using System.ComponentModel.DataAnnotations;

namespace Popfetti.Models.ViewModels
{
    public class SellerDashboardVM
    {
        public int ActiveListingsCount { get; set; }
        public int PendingShipmentsCount { get; set; }
        public decimal TotalRevenue { get; set; }
        public decimal TodaySales { get; set; }

        // ECharts Visualization Data
        public List<string> TrendDates { get; set; } = new();
        public List<decimal> DailyRevenue { get; set; } = new();
        public List<int> DailyUnits { get; set; } = new();
        public List<ChartItemVM> InventoryHealth { get; set; } = new();

        public List<Orders> RecentOrders { get; set; } = new();
        public List<MusicVinyl> RecentListings { get; set; } = new();
    }

    public class SellerCatalogVM
    {
        public List<MusicVinyl> Items { get; set; } = new();
        public int TotalItems { get; set; }
        public int PageIndex { get; set; } = 1;
        public int PageSize { get; set; } = 20;
        public int TotalPages => PageSize > 0 ? (int)Math.Ceiling((double)TotalItems / PageSize) : 1;

        public string? SearchTerm { get; set; }
        public string StatusFilter { get; set; } = "All"; // All, Active, Draft, Archived
        public int? GenreId { get; set; }
        public int? TypeId { get; set; }

        public List<MusicGenre> Genres { get; set; } = new();
        public List<MusicVinylType> VinylTypes { get; set; } = new();
    }

    public class SellerCreateEditVinylVM
    {
        public long Id { get; set; }

        [Required(ErrorMessage = "Title is required.")]
        [MaxLength(200)]
        public string Title { get; set; } = string.Empty;

        [Required(ErrorMessage = "Price is required.")]
        [Range(0.01, 1000000.00, ErrorMessage = "Price must be greater than £0.00")]
        public decimal Price { get; set; }

        [Required(ErrorMessage = "Stock quantity is required.")]
        [Range(0, 100000, ErrorMessage = "Stock must be between 0 and 100,000")]
        public int Stock { get; set; } = 0;

        [MaxLength(100)]
        public string? OriginLocation { get; set; } = "London, UK";

        [MaxLength(100)]
        public string? Composer { get; set; }

        [MaxLength(100)]
        public string? Label { get; set; }

        [MaxLength(100)]
        public string? Property { get; set; }

        [MaxLength(100)]
        public string? Artist { get; set; }

        [Required(ErrorMessage = "Vinyl format is required.")]
        public int TypeId { get; set; }

        [Required(ErrorMessage = "Music genre is required.")]
        public int GenreId { get; set; }

        [MaxLength(100)]
        public string? SpecialEditionTag { get; set; }

        public string? Description { get; set; }

        [MaxLength(500)]
        public string? CoverImage { get; set; }

        public string? DetailImages { get; set; } // JSON array of image URLs

        [MaxLength(500)]
        public string? PreviewAudioUrl { get; set; }

        public string? Tracklist { get; set; }

        [Required]
        public string Status { get; set; } = "Active"; // Active, Draft, Archived

        public string AuditStatus { get; set; } = "Pending";
        public string? AuditReason { get; set; }
    }

    public class SellerFulfillmentVM
    {
        public List<Orders> Orders { get; set; } = new();
        public int TotalOrders { get; set; }
        public int PageIndex { get; set; } = 1;
        public int PageSize { get; set; } = 20;
        public int TotalPages => PageSize > 0 ? (int)Math.Ceiling((double)TotalOrders / PageSize) : 1;

        public string? SearchTerm { get; set; }
        public string StatusFilter { get; set; } = "All"; // All, PendingShipment, Shipped, Completed
    }

    public class DispatchOrderRequest
    {
        public long OrderId { get; set; }

        [Required(ErrorMessage = "Carrier selection is mandatory.")]
        public string Carrier { get; set; } = string.Empty;

        [Required(ErrorMessage = "Tracking number is mandatory.")]
        public string TrackingNumber { get; set; } = string.Empty;
    }
}
