using System.Text.Json.Serialization;

namespace Popfetti.Models.ViewModels
{
    // бя Jin Jiayi Core Contribution:
    // Defines the data model for the admin dashboard.
    // Contains platform statistics, recent orders, pending vinyls, and chart data.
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
        // Stores the date labels, daily GMV, daily order counts, and genre distribution
        // used by ECharts to render dashboard visualizations.
        public List<string> TrendDates { get; set; } = new();
        public List<decimal> DailyGmv { get; set; } = new();
        public List<int> DailyOrders { get; set; } = new();
        public List<ChartItemVM> GenreDistribution { get; set; } = new();
    }
    // Represents one item in the dashboard chart data.
    // JSON property names are explicitly defined for front-end chart integration.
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
    // бя Jin Jiayi Core Contribution:
    // Holds the product audit list, pagination details, search criteria,
    // audit status, genre filter, and vinyl type filter.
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
    // Represents an individual user record displayed in the admin user management page.
    // Includes account details, role, status, and registration date.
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
    // бя Jin Jiayi Core Contribution:
    // Holds the user list, total user count, pagination information,
    // keyword search, role filter, and account status filter.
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
    // бя Jin Jiayi Core Contribution:
    // Holds the global order list, total order count, pagination information,
    // keyword search, and order status filter.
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
    // Defines the request data required for batch product rejection.
    // Contains the selected product IDs and the rejection reason.
    public class BatchRejectRequest
    {
        public List<long> Ids { get; set; } = new();
        public string Reason { get; set; } = string.Empty;
    }
}
