//jjy--//
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Popfetti.Models;
using Popfetti.Models.ViewModels;
using Popfetti.Services.Interfaces;
using Popfetti.Utility;

namespace Popfetti.web.Controllers
{
    /// <summary>
    /// Thin Controller for Platform Administration & Governance.
    /// Delegates system metrics, catalog auditing, user moderation, and global order tracking
    /// to <see cref="IAdminService"/>.
    /// </summary>
    [Authorize(Roles = SD.Role_Admin)]
    public class AdminController : Controller
    {
        private readonly IAdminService _adminService;
        private readonly UserManager<ApplicationUser> _userManager;

        public AdminController(
            IAdminService adminService,
            UserManager<ApplicationUser> userManager)
        {
            _adminService = adminService;
            _userManager = userManager;
        }

        // 1. Admin Dashboard (/Admin/Dashboard)
        [HttpGet]
        public async Task<IActionResult> Dashboard()
        {
            var vm = await _adminService.GetDashboardAsync();
            return View(vm);
        }

        // 2. Product Audit Pipeline (/Admin/ProductAudit or /Admin/Audit)
        [HttpGet]
        public async Task<IActionResult> ProductAudit(
            string? q = null,
            string status = "All",
            int? genreId = null,
            int? typeId = null,
            int page = 1,
            int pageSize = 10)
        {
            var vm = await _adminService.GetProductAuditListAsync(q, status, genreId, typeId, page, pageSize);
            return View(vm);
        }

        [HttpGet]
        public IActionResult Audit(string? q, string status = "All", int? genreId = null, int? typeId = null, int page = 1, int pageSize = 10)
        {
            return RedirectToAction("ProductAudit", new { q, status, genreId, typeId, page, pageSize });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ApproveProduct(long id)
        {
            var (success, message) = await _adminService.ApproveProductAsync(id);
            return Json(new { success, message });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RejectProduct(long id, string reason)
        {
            var (success, message) = await _adminService.RejectProductAsync(id, reason);
            return Json(new { success, message });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> BatchApprove([FromBody] List<long> ids)
        {
            var (success, message) = await _adminService.BatchApproveAsync(ids);
            return Json(new { success, message });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> BatchReject([FromBody] BatchRejectRequest req)
        {
            var (success, message) = await _adminService.BatchRejectAsync(req);
            return Json(new { success, message });
        }

        // 3. User Management & Risk Control (/Admin/UserManagement or /Admin/Users)
        [HttpGet]
        public async Task<IActionResult> UserManagement(
            string? q = null,
            string role = "All",
            string status = "All",
            int page = 1,
            int pageSize = 8)
        {
            var vm = await _adminService.GetUserManagementListAsync(q, role, status, page, pageSize);
            return View(vm);
        }

        [HttpGet]
        public IActionResult Users(string? q, string role = "All", string status = "All", int page = 1, int pageSize = 8)
        {
            return RedirectToAction("UserManagement", new { q, role, status, page, pageSize });
        }

        [HttpGet]
        public IActionResult ToggleUserStatus() => RedirectToAction("UserManagement");

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ToggleUserStatus(string userId, string newStatus)
        {
            var currentUserId = _userManager.GetUserId(User) ?? string.Empty;
            var (success, message, id, status) = await _adminService.ToggleUserStatusAsync(currentUserId, userId, newStatus);
            return Json(new { success, message, userId = id, status });
        }

        // 4. Global Order Monitoring (/Admin/GlobalOrders or /Admin/Orders)
        [HttpGet]
        public async Task<IActionResult> GlobalOrders(
            string? q = null,
            string status = "All",
            int page = 1,
            int pageSize = 8)
        {
            var vm = await _adminService.GetGlobalOrdersAsync(q, status, page, pageSize);
            return View(vm);
        }

        [HttpGet]
        public IActionResult Orders(string? q, string status = "All", int page = 1, int pageSize = 8)
        {
            return RedirectToAction("GlobalOrders", new { q, status, page, pageSize });
        }

        // GET: Order Snapshot Detail API for Modal
        [HttpGet]
        public async Task<IActionResult> OrderDetail(long id)
        {
            var result = await _adminService.GetOrderDetailAsync(id);
            return Json(result);
        }
    }
}
