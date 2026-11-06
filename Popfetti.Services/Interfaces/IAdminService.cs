using Popfetti.Models.ViewModels;

namespace Popfetti.Services.Interfaces
{
    public interface IAdminService
    {
        Task<AdminDashboardVM> GetDashboardAsync();
        Task<ProductAuditVM> GetProductAuditListAsync(string? q, string status, int? genreId, int? typeId, int page, int pageSize);
        Task<(bool Success, string Message)> ApproveProductAsync(long id);
        Task<(bool Success, string Message)> RejectProductAsync(long id, string reason);
        Task<(bool Success, string Message)> BatchApproveAsync(List<long> ids);
        Task<(bool Success, string Message)> BatchRejectAsync(BatchRejectRequest req);
        Task<UserManagementVM> GetUserManagementListAsync(string? q, string role, string status, int page, int pageSize);
        Task<(bool Success, string Message, string? UserId, string? Status)> ToggleUserStatusAsync(string currentAdminId, string userId, string newStatus);
        Task<GlobalOrdersVM> GetGlobalOrdersAsync(string? q, string status, int page, int pageSize);
        Task<object> GetOrderDetailAsync(long id);
    }
}
