// Author: Jinhao Liu (Merchant Portal & Inventory Specialist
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
    /// Thin Controller for Merchant & Seller Operations.
    /// Delegates catalog queries, vinyl CRUD, and analytics to <see cref="IVinylService"/>,
    /// and fulfillment & Royal Mail logistics dispatching to <see cref="IOrderService"/>.
    /// </summary>
    [Authorize(Roles = SD.Role_Seller)]
    public class SellerController : Controller
    {
        private readonly IVinylService _vinylService;
        private readonly IOrderService _orderService;
        private readonly UserManager<ApplicationUser> _userManager;

        public SellerController(
            IVinylService vinylService,
            IOrderService orderService,
            UserManager<ApplicationUser> userManager)
        {
            _vinylService = vinylService;
            _orderService = orderService;
            _userManager = userManager;
        }

        // 1. Seller Dashboard (ECharts 30-Day Trends, Health Distribution)
        [HttpGet]
        public async Task<IActionResult> Dashboard()
        {
            var seller = await _userManager.GetUserAsync(User);
            if (seller == null) return Challenge();
            ViewBag.SellerShopName = seller.ShopName ?? "";

            var vm = await _vinylService.GetSellerDashboardAsync(User);
            return View(vm);
        }

        // 2. Vinyl Catalog Management (Search, Filters, Pagination)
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
            ViewBag.SellerShopName = seller.ShopName ?? "";

            var vm = await _vinylService.GetSellerCatalogAsync(User, q, status, genreId, typeId, page, pageSize);
            return View(vm);
        }

        // 3. Get Single Vinyl Details for Edit Modal
        [HttpGet]
        public async Task<IActionResult> GetVinyl(long id)
        {
            var res = await _vinylService.GetVinylForEditAsync(User, id);
            return Json(res);
        }

        // 4. Save Vinyl (Create / Edit)
        [HttpPost]
        public async Task<IActionResult> SaveVinyl(SellerCreateEditVinylVM model)
        {
            if (!ModelState.IsValid)
            {
                var errors = string.Join("; ", ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage));
                return Json(new { success = false, message = errors });
            }

            var res = await _vinylService.SaveVinylAsync(User, model);
            return Json(res);
        }

        // 5. Toggle Vinyl Status (Active <-> Draft <-> Archived)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ToggleVinylStatus(long id, string status)
        {
            var res = await _vinylService.ToggleVinylStatusAsync(User, id, status);
            return Json(res);
        }

        // 6. Delete or Archive Vinyl
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteVinyl(long id)
        {
            var res = await _vinylService.DeleteVinylAsync(User, id);
            return Json(res);
        }

        // 7. Order Fulfillment Management
        [HttpGet]
        public async Task<IActionResult> Fulfillment(
            string? q = null,
            string status = "All",
            int page = 1,
            int pageSize = 8)
        {
            var seller = await _userManager.GetUserAsync(User);
            if (seller == null) return Challenge();
            ViewBag.SellerShopName = seller.ShopName ?? "";

            var vm = await _orderService.GetSellerFulfillmentOrdersAsync(User, q, status, page, pageSize);
            return View(vm);
        }

        // 8. Dispatch Order (Royal Mail Fulfillment)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DispatchOrder(DispatchOrderRequest request)
        {
            var res = await _orderService.DispatchOrderAsync(User, request);
            return Json(res);
        }
    }
}
