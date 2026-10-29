using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Popfetti.Services.Interfaces;
using Popfetti.web.Models;
// Author: MengZe Yan (Storefront UI & Catalog Specialist)
namespace Popfetti.web.Controllers
{
    /// <summary>
    /// Thin Controller for Public Storefront.
    /// Delegates homepage curation, collection filtering, and album details to <see cref="IVinylService"/>.
    /// </summary>
    public class HomeController : Controller
    {
        private readonly IVinylService _vinylService;
        private readonly ILogger<HomeController> _logger;

        public HomeController(IVinylService vinylService, ILogger<HomeController> logger)
        {
            _vinylService = vinylService;
            _logger = logger;
        }

        // 1. Homepage Dedicated Layout (Home/Index.cshtml)
        public IActionResult Index()
        {
            var vm = _vinylService.GetHomeViewModel();
            return View(vm);
        }

        // 2. Core Subpage Template (All Music / New Releases / Vinyl Essentials / Studio Albums / EPs / Singles)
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
            var vm = _vinylService.GetCollectionViewModel(
                category,
                stockStatus,
                typeId,
                genreId,
                artist,
                composer,
                property,
                label,
                q,
                sortBy,
                page);

            return View(vm);
        }

        // 3. Product Details Page (Home/Details.cshtml)
        public IActionResult Details(long id)
        {
            var vm = _vinylService.GetVinylDetails(id);
            if (vm == null)
            {
                return RedirectToAction(nameof(Collection), new { category = "all-music" });
            }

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
