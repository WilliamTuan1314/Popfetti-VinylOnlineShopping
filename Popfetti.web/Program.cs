using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Popfetti.DataAccess.Data;
using Popfetti.DataAccess.DbInitializer;
using Popfetti.DataAccess.Repository;
using Popfetti.DataAccess.Repository.IRepository;
using Popfetti.DataAccess.Security;
using Popfetti.Models;
using Popfetti.Services.Implementations;
using Popfetti.Services.Interfaces;
using Popfetti.Utility;

var builder = WebApplication.CreateBuilder(args);

// 1. Register DbContext (SQL Server)
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection") 
    ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");

builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(connectionString));

// 2. Register ASP.NET Core Identity with strong password security policy (including whitespace prevention)
builder.Services.AddIdentity<ApplicationUser, IdentityRole>(options =>
{
    // Enforce strong password rules: length >= 8, must contain uppercase, lowercase, digit, and special symbol
    options.Password.RequireDigit = true;
    options.Password.RequireLowercase = true;
    options.Password.RequireUppercase = true;
    options.Password.RequireNonAlphanumeric = true;
    options.Password.RequiredLength = 8;
    options.Password.RequiredUniqueChars = 1;

    // Account uniqueness rules
    options.User.RequireUniqueEmail = true;
    options.SignIn.RequireConfirmedAccount = false;
})
.AddEntityFrameworkStores<ApplicationDbContext>()
.AddPasswordValidator<CustomPasswordValidator<ApplicationUser>>() // Custom password validator: strictly prohibits whitespace characters in passwords
.AddDefaultTokenProviders();

// 3. Configure secure Application Cookie (HttpOnly, SameSite, Secure)
builder.Services.ConfigureApplicationCookie(options =>
{
    options.Cookie.HttpOnly = true;
    options.Cookie.SameSite = SameSiteMode.Lax;
    options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
    options.LoginPath = "/Account/Login";
    options.LogoutPath = "/Account/Logout";
    options.AccessDeniedPath = "/Account/AccessDenied";
});

// 4. Dependency Injection: Unit of Work and DbInitializer
builder.Services.AddScoped<IUnitOfWork, UnitOfWork>();
builder.Services.AddScoped<IDbInitializer, DbInitializer>();

// 4.5 Business Services Layer (N-Tier Architecture)
builder.Services.AddScoped<ICartService, CartService>();
builder.Services.AddScoped<IOrderService, OrderService>();
builder.Services.AddScoped<IVinylService, VinylService>();
builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddScoped<IUserService, UserService>();
builder.Services.AddScoped<IAdminService, AdminService>();

// 5. Register MemoryCache (for verification codes and 60s cooldown) and email sender service (QQ SMTP)
builder.Services.AddMemoryCache();
builder.Services.AddScoped<IEmailSender, EmailSender>();

// Configure Antiforgery to accept RequestVerificationToken header
builder.Services.AddAntiforgery(options =>
{
    options.HeaderName = "RequestVerificationToken";
});

// 6. Register MVC controllers and views (support Razor runtime compilation in debug mode)
var mvcBuilder = builder.Services.AddControllersWithViews();
#if DEBUG
mvcBuilder.AddRazorRuntimeCompilation();
#endif

var app = builder.Build();

// 7. Standardize global site culture and localization to en-GB (ensures English month formatting, e.g. Oct instead of Chinese, and £ currency)
var defaultCulture = new System.Globalization.CultureInfo("en-GB");
System.Globalization.CultureInfo.DefaultThreadCurrentCulture = defaultCulture;
System.Globalization.CultureInfo.DefaultThreadCurrentUICulture = defaultCulture;

var localizationOptions = new RequestLocalizationOptions
{
    DefaultRequestCulture = new Microsoft.AspNetCore.Localization.RequestCulture(defaultCulture),
    SupportedCultures = new List<System.Globalization.CultureInfo> { defaultCulture },
    SupportedUICultures = new List<System.Globalization.CultureInfo> { defaultCulture }
};
app.UseRequestLocalization(localizationOptions);

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();

// Authentication and authorization middleware
app.UseAuthentication();
app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();
