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
    // бя Jin Jiayi Core Contribution:
    // Restricts all actions in this controller to users with the Admin role.
    // This protects the administration dashboard and management functions from unauthorized access.
    [Authorize(Roles = SD.Role_Admin)]
    public class AdminController : Controller
    {
        private readonly IAdminService _adminService;
        private readonly UserManager<ApplicationUser> _userManager;

        // Initializes the controller with the admin service and ASP.NET Core Identity user manager.
        // The admin service handles administrative business logic, while UserManager provides the current user's identity information.
        public AdminController(
            IAdminService adminService,
            UserManager<ApplicationUser> userManager)
        {
            _adminService = adminService;
            _userManager = userManager;
        }

        // 1. Admin Dashboard (/Admin/Dashboard)
        //бя Jin Jiayi Core Contribution:
        // Loads aggregated platform statistics from AdminService and passes them to the dashboard view.
        [HttpGet]
        public async Task<IActionResult> Dashboard()
        {
            var vm = await _adminService.GetDashboardAsync();
            return View(vm);
        }

        // 2. Product Audit Pipeline (/Admin/ProductAudit or /Admin/Audit)
        //бя Jin Jiayi Core Contribution:
        // Displays products awaiting administrative review.
        // Supports keyword search, audit status filtering, genre and type filtering, and pagination.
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
        // Approves a single product by delegating the operation to AdminService.
        // Returns the operation result as JSON for the front-end to process.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ApproveProduct(long id)
        {
            var (success, message) = await _adminService.ApproveProductAsync(id);
            return Json(new { success, message });
        }
        // Rejects a single product using the supplied rejection reason.
        // Returns the operation result as JSON.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RejectProduct(long id, string reason)
        {
            var (success, message) = await _adminService.RejectProductAsync(id, reason);
            return Json(new { success, message });
        }
        // Approves multiple selected products in one request.
        // Receives the selected product IDs from the request body.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> BatchApprove([FromBody] List<long> ids)
        {
            var (success, message) = await _adminService.BatchApproveAsync(ids);
            return Json(new { success, message });
        }
        // Rejects multiple selected products using the batch rejection request.
        // Delegates the validation and business logic to AdminService.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> BatchReject([FromBody] BatchRejectRequest req)
        {
            var (success, message) = await _adminService.BatchRejectAsync(req);
            return Json(new { success, message });
        }

        // 3. User Management & Risk Control (/Admin/UserManagement or /Admin/Users)
        // бя Jin Jiayi Core Contribution:
        // Displays the user management page with keyword search, role filtering,
        // account status filtering, and pagination.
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
        // бя Jin Jiayi Core Contribution:
        // Gets the ID of the currently logged-in administrator and delegates the target user's
        // status change to AdminService. Returns the updated user information as JSON.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ToggleUserStatus(string userId, string newStatus)
        {
            var currentUserId = _userManager.GetUserId(User) ?? string.Empty;
            var (success, message, id, status) = await _adminService.ToggleUserStatusAsync(currentUserId, userId, newStatus);
            return Json(new { success, message, userId = id, status });
        }

        // 4. Global Order Monitoring (/Admin/GlobalOrders or /Admin/Orders)
        // бя Jin Jiayi Core Contribution:
        // Displays the global order monitoring page with keyword search,
        // order status filtering, and pagination.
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
        // Provides order snapshot details as JSON for the front-end modal.
        // Retrieves the order information through AdminService.
        [HttpGet]
        public async Task<IActionResult> OrderDetail(long id)
        {
            var result = await _adminService.GetOrderDetailAsync(id);
            return Json(result);
        }
    }
}
