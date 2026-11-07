// Author: Leyang Sun (Identity & Security Specialist) | Account Management, Authentication, and Buyer Orders Controller` |
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Popfetti.Models.ViewModels;
using Popfetti.Services.Interfaces;

namespace Popfetti.web.Controllers
{
    /// <summary>
    /// Thin Controller for Account Management, Authentication, and Buyer Orders.
    /// Delegates auth & registration to <see cref="IAuthService"/>,
    /// profile & address operations to <see cref="IUserService"/>,
    /// order lifecycle & tracking to <see cref="IOrderService"/>,
    /// and pending payment operations to <see cref="ICartService"/>.
    /// </summary>
    public class AccountController : Controller
    {
        private readonly IAuthService _authService;
        private readonly IUserService _userService;
        private readonly IOrderService _orderService;
        private readonly ICartService _cartService;
        private readonly IWebHostEnvironment _env;

        public AccountController(
            IAuthService authService,
            IUserService userService,
            IOrderService orderService,
            ICartService cartService,
            IWebHostEnvironment env)
        {
            _authService = authService;
            _userService = userService;
            _orderService = orderService;
            _cartService = cartService;
            _env = env;
        }

        // =========================================================================
        // 1. AUTHENTICATION & REGISTRATION
        // =========================================================================
        [HttpGet]
        public IActionResult Login(string? returnUrl = null)
        {
            if (_authService.IsSignedIn(User))
            {
                return RedirectToAction("Index", "Home");
            }

            ViewData["ReturnUrl"] = returnUrl;
            return View(new LoginViewModel { ReturnUrl = returnUrl });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(LoginViewModel model, string? returnUrl = null)
        {
            returnUrl ??= Url.Content("~/");
            ViewData["ReturnUrl"] = returnUrl;

            if (ModelState.IsValid)
            {
                var (succeeded, isLockedOut, isSuspended, errorMessage) = await _authService.LoginAsync(model.Email, model.Password, model.RememberMe);
                if (succeeded)
                {
                    if (Url.IsLocalUrl(returnUrl))
                    {
                        return LocalRedirect(returnUrl);
                    }
                    return RedirectToAction("Index", "Home");
                }

                if (isLockedOut)
                {
                    ModelState.AddModelError(string.Empty, "This account has been temporarily locked due to multiple failed login attempts. Please try again later.");
                    return View(model);
                }

                if (isSuspended)
                {
                    ModelState.AddModelError(string.Empty, errorMessage ?? "Your account has been suspended by the administrator.");
                    return View(model);
                }

                ModelState.AddModelError(string.Empty, errorMessage ?? "Invalid email address or password.");
            }

            return View(model);
        }

        [HttpGet]
        public IActionResult Register(string? returnUrl = null)
        {
            if (_authService.IsSignedIn(User))
            {
                return RedirectToAction("Index", "Home");
            }

            ViewData["ReturnUrl"] = returnUrl;
            return View(new RegisterViewModel { ReturnUrl = returnUrl });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Register(RegisterViewModel model, string? returnUrl = null)
        {
            returnUrl ??= Url.Content("~/");
            ViewData["ReturnUrl"] = returnUrl;

            if (ModelState.IsValid)
            {
                var (succeeded, errors) = await _authService.RegisterAsync(model);
                if (succeeded)
                {
                    if (Url.IsLocalUrl(returnUrl))
                    {
                        return LocalRedirect(returnUrl);
                    }
                    return RedirectToAction("Index", "Home");
                }

                if (errors != null)
                {
                    foreach (var error in errors)
                    {
                        ModelState.AddModelError(string.Empty, error);
                    }
                }
            }

            return View(model);
        }

        [HttpGet]
        public IActionResult ForgotPassword()
        {
            if (_authService.IsSignedIn(User))
            {
                return RedirectToAction("Index", "Home");
            }

            return View(new ForgotPasswordViewModel());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ForgotPassword(ForgotPasswordViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var (succeeded, errorMessage, errors) = await _authService.ForgotPasswordAsync(model);
            if (succeeded)
            {
                TempData["SuccessMessage"] = "Your password has been successfully reset. Please sign in with your new password.";
                return RedirectToAction("Login");
            }

            if (!string.IsNullOrEmpty(errorMessage))
            {
                ModelState.AddModelError(errorMessage.Contains("code", StringComparison.OrdinalIgnoreCase) ? "Code" : string.Empty, errorMessage);
            }
            if (errors != null)
            {
                foreach (var err in errors)
                {
                    ModelState.AddModelError(string.Empty, err);
                }
            }

            return View(model);
        }

        [HttpPost]
        public async Task<IActionResult> SendVerificationCode(string? email)
        {
            if (string.IsNullOrWhiteSpace(email) && Request.HasJsonContentType())
            {
                try
                {
                    var req = await Request.ReadFromJsonAsync<SendCodeRequest>();
                    email = req?.Email;
                }
                catch { }
            }

            var (succeeded, message) = await _authService.SendVerificationCodeAsync(email, User);
            return Json(new { success = succeeded, message });
        }

        // =========================================================================
        // 2. PROFILE & SETTINGS
        // =========================================================================
        [HttpGet]
        [Authorize]
        public async Task<IActionResult> Profile(string? tab = null)
        {
            var model = await _userService.GetProfileAsync(User, tab);
            if (model == null) return RedirectToAction("Login");

            ViewData["ActiveTab"] = tab;
            return View(model);
        }

        [HttpGet]
        [Authorize]
        public IActionResult UpdateProfile() => RedirectToAction("Profile");

        [HttpPost]
        [Authorize]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateProfile(ProfileViewModel model)
        {
            var (succeeded, message, avatarUrl, displayName, shopName, errorMsg) =
                await _userService.UpdateProfileAsync(User, model, _env.WebRootPath);

            if (Request.Headers["X-Requested-With"] == "XMLHttpRequest")
            {
                return Json(new
                {
                    success = succeeded,
                    message = succeeded ? message : errorMsg,
                    avatarUrl,
                    displayName,
                    shopName
                });
            }

            if (!succeeded)
            {
                ModelState.AddModelError(string.Empty, errorMsg ?? message);
                return View("Profile", model);
            }

            TempData["SuccessMessage"] = message;
            return RedirectToAction("Profile");
        }

        [HttpPost]
        [Authorize]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ChangePassword(ChangePasswordViewModel model)
        {
            var (succeeded, message, errorMsg) = await _userService.ChangePasswordAsync(User, model);

            if (Request.Headers["X-Requested-With"] == "XMLHttpRequest")
            {
                return Json(new { success = succeeded, message = succeeded ? message : errorMsg });
            }

            if (!succeeded)
            {
                TempData["ErrorMessage"] = errorMsg ?? message;
                return RedirectToAction("Profile", new { tab = "password" });
            }

            TempData["SuccessMessage"] = message;
            return RedirectToAction("Profile", new { tab = "password" });
        }

        // =========================================================================
        // 3. ADDRESS BOOK
        // =========================================================================
        [HttpGet]
        [Authorize]
        public async Task<IActionResult> Addresses()
        {
            var vm = await _userService.GetAddressListAsync(User);
            return View(vm);
        }

        [HttpPost]
        [Authorize]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddAddress([Bind(Prefix = "NewAddress")] AddressViewModel? newAddress, AddressViewModel? model)
        {
            var (succeeded, errorMsg) = await _userService.AddAddressAsync(User, newAddress, model);
            if (!succeeded)
            {
                TempData["ErrorMessage"] = errorMsg ?? "Failed to save address.";
            }
            else
            {
                TempData["SuccessMessage"] = "Shipping address added successfully.";
            }
            return RedirectToAction("Addresses");
        }

        [HttpPost]
        [Authorize]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateAddress(AddressViewModel model)
        {
            var (succeeded, errorMsg) = await _userService.UpdateAddressAsync(User, model);
            if (!succeeded)
            {
                TempData["ErrorMessage"] = errorMsg ?? "Failed to update address.";
            }
            else
            {
                TempData["SuccessMessage"] = "Shipping address updated successfully.";
            }
            return RedirectToAction("Addresses");
        }

        [HttpPost]
        [Authorize]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SetDefaultAddress(long id)
        {
            var succeeded = await _userService.SetDefaultAddressAsync(User, id);
            if (succeeded)
            {
                TempData["SuccessMessage"] = "Default shipping destination updated.";
            }
            else
            {
                TempData["ErrorMessage"] = "Failed to update default address.";
            }
            return RedirectToAction("Addresses");
        }

        [HttpPost]
        [Authorize]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteAddress(long id)
        {
            var succeeded = await _userService.DeleteAddressAsync(User, id);
            if (succeeded)
            {
                TempData["SuccessMessage"] = "Shipping address removed.";
            }
            else
            {
                TempData["ErrorMessage"] = "Failed to remove address.";
            }
            return RedirectToAction("Addresses");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Logout()
        {
            await _authService.SignOutAsync();
            return RedirectToAction("Index", "Home");
        }

        [HttpGet]
        public IActionResult AccessDenied()
        {
            return View();
        }

        // =========================================================================
        // 4. BUYER ORDER TRACKING & FULFILLMENT
        // =========================================================================
        [HttpGet]
        [Authorize]
        public async Task<IActionResult> MyOrders(string status = "All", int page = 1, int pageSize = 5)
        {
            var vm = await _orderService.GetBuyerOrdersAsync(User, status, page, pageSize);
            ViewBag.PendingPaymentCount = vm.PendingPaymentCount;
            return View(vm);
        }

        [HttpPost]
        [Authorize]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ConfirmReceipt(long orderId)
        {
            var res = await _orderService.ConfirmReceiptAsync(User, orderId);
            return Json(res);
        }

        [HttpPost]
        [Authorize]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> PayPendingOrder(long orderId)
        {
            var res = await _cartService.PayPendingOrderAsync(User, new PayPendingOrderRequest { OrderId = orderId });
            return Json(res);
        }

        [HttpPost]
        [Authorize]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CancelPendingOrder(long orderId)
        {
            var res = await _cartService.CancelPendingOrderAsync(User, new CancelPendingOrderRequest { OrderId = orderId });
            return Json(res);
        }

        [HttpGet]
        public async Task<IActionResult> GetOrderTracking(long orderId)
        {
            var res = await _orderService.GetOrderTrackingAsync(orderId);
            return Json(res);
        }

        [HttpPost]
        [Authorize]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SubmitReview(SubmitReviewRequest request)
        {
            if (!ModelState.IsValid)
            {
                var error = ModelState.Values.SelectMany(v => v.Errors).FirstOrDefault()?.ErrorMessage ?? "Invalid review data.";
                return Json(new { success = false, message = error });
            }

            var res = await _orderService.SubmitReviewAsync(User, request, _env.WebRootPath);
            return Json(res);
        }
    }
}
