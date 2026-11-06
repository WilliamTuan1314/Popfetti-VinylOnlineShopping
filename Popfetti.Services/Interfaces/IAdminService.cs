using Popfetti.Models.ViewModels;

namespace Popfetti.Services.Interfaces
{
    // бя Jin Jiayi Core Contribution:
    // Defines the contract for administrative operations.
    // AdminService implements these methods to support dashboard statistics,
    // product auditing, user management, and global order monitoring.
    public interface IAdminService
    {
        // Retrieves aggregated statistics and data required by the admin dashboard.
        Task<AdminDashboardVM> GetDashboardAsync();
        // Retrieves products for audit with keyword search, status, genre, and type filters,
        // together with pagination information.
        Task<ProductAuditVM> GetProductAuditListAsync(string? q, string status, int? genreId, int? typeId, int page, int pageSize);
        // Approves a single product identified by its ID and returns the operation result.
        Task<(bool Success, string Message)> ApproveProductAsync(long id);
        // Rejects a single product with a specified reason and returns the operation result.
        Task<(bool Success, string Message)> RejectProductAsync(long id, string reason);
        // Approves multiple products using their IDs and returns the batch operation result.
        Task<(bool Success, string Message)> BatchApproveAsync(List<long> ids);
        // Rejects multiple products using the supplied batch rejection request.
        Task<(bool Success, string Message)> BatchRejectAsync(BatchRejectRequest req);
        // Retrieves users for the admin management page with search, role, status, and pagination options.
        Task<UserManagementVM> GetUserManagementListAsync(string? q, string role, string status, int page, int pageSize);
        // Changes a user's account status and returns the operation result,
        // including the affected user ID and updated status.
        Task<(bool Success, string Message, string? UserId, string? Status)> ToggleUserStatusAsync(string currentAdminId, string userId, string newStatus);
        // Retrieves global orders with keyword search, status filtering, and pagination.
        Task<GlobalOrdersVM> GetGlobalOrdersAsync(string? q, string status, int page, int pageSize);
        // Retrieves detailed information for a specific order identified by its ID.
        Task<object> GetOrderDetailAsync(long id);
    }
}
