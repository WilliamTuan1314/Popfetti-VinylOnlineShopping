using System.Text.Json.Serialization;

namespace Popfetti.Models.ViewModels
{
    public class AdminDashboardVM
    {
        public int ActiveVinylCount { get; set; }
        public int TotalOrderCount { get; set; }
        public decimal TotalGMV { get; set; }
        public decimal MonthlyGMV { get; set; }
        public int PendingAuditCount { get; set; }
        public int TotalUserCount { get; set; }
        public List<Orders> RecentOrders { get; set; } = new();
        public List<MusicVinyl> RecentPendingVinyls { get; set; } = new();

        // ECharts Visualization Data
        public List<string> TrendDates { get; set; } = new();
        public List<decimal> DailyGmv { get; set; } = new();
        public List<int> DailyOrders { get; set; } = new();
        public List<ChartItemVM> GenreDistribution { get; set; } = new();
    }

    public class ChartItemVM
    {
        [JsonPropertyName("name")]
        public string Name { get; set; } = string.Empty;

        [JsonPropertyName("value")]
        public decimal Value { get; set; }

        [JsonPropertyName("sales")]
        public decimal Sales { get; set; }

        [JsonPropertyName("unitsSold")]
        public int UnitsSold { get; set; }
    }

    public class ProductAuditVM
    {
        public List<MusicVinyl> Items { get; set; } = new();
        public int TotalItems { get; set; }
        public int PageIndex { get; set; } = 1;
        public int PageSize { get; set; } = 20;
        public int TotalPages => PageSize > 0 ? (int)Math.Ceiling((double)TotalItems / PageSize) : 1;

        public string? SearchTerm { get; set; }
        public string AuditStatus { get; set; } = "All"; // All, Pending, Approved, Rejected
        public int? GenreId { get; set; }
        public int? TypeId { get; set; }

        public List<MusicGenre> Genres { get; set; } = new();
        public List<MusicVinylType> VinylTypes { get; set; } = new();
    }

    public class UserItemVM
    {
        public string Id { get; set; } = string.Empty;
        public string UserName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string FullName { get; set; } = string.Empty;
        public string? PhoneNumber { get; set; }
        public string? AvatarUrl { get; set; }
        public string RoleName { get; set; } = string.Empty;
        public string Status { get; set; } = "Active"; // Active, Suspended, Inactive
        public DateTime CreatedAt { get; set; }
    }

    public class UserManagementVM
    {
        public List<UserItemVM> Users { get; set; } = new();
        public int TotalUsers { get; set; }
        public int PageIndex { get; set; } = 1;
        public int PageSize { get; set; } = 20;
        public int TotalPages => PageSize > 0 ? (int)Math.Ceiling((double)TotalUsers / PageSize) : 1;

        public string? SearchTerm { get; set; }
        public string RoleFilter { get; set; } = "All"; // All, Buyer, Seller, Admin
        public string StatusFilter { get; set; } = "All"; // All, Active, Suspended
    }

    public class GlobalOrdersVM
    {
        public List<Orders> Orders { get; set; } = new();
        public int TotalOrders { get; set; }
        public int PageIndex { get; set; } = 1;
        public int PageSize { get; set; } = 20;
        public int TotalPages => PageSize > 0 ? (int)Math.Ceiling((double)TotalOrders / PageSize) : 1;

        public string? SearchTerm { get; set; }
        public string StatusFilter { get; set; } = "All"; // All, PendingPayment, PendingShipment, Shipped, Completed, Closed, Cancelled
    }

    public class BatchRejectRequest
    {
        public List<long> Ids { get; set; } = new();
        public string Reason { get; set; } = string.Empty;
    }
}
