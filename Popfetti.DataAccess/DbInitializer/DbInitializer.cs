using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Popfetti.DataAccess.Data;
using Popfetti.Models;
using Popfetti.Utility;

namespace Popfetti.DataAccess.DbInitializer
{
    public class DbInitializer : IDbInitializer
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly RoleManager<IdentityRole> _roleManager;
        private readonly ApplicationDbContext _db;

        public DbInitializer(
            UserManager<ApplicationUser> userManager,
            RoleManager<IdentityRole> roleManager,
            ApplicationDbContext db)
        {
            _userManager = userManager;
            _roleManager = roleManager;
            _db = db;
        }

        public void Initialize()
        {
            // 1. Apply pending database migrations if any
            try
            {
                if (_db.Database.GetPendingMigrations().Any())
                {
                    _db.Database.Migrate();
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Database Migration Exception: {ex.Message}");
            }

            // 2. Seed system roles (Admin, Seller, Buyer, Customer)
            if (!_roleManager.RoleExistsAsync(SD.Role_Buyer).GetAwaiter().GetResult())
            {
                _roleManager.CreateAsync(new IdentityRole(SD.Role_Buyer)).GetAwaiter().GetResult();
            }
            if (!_roleManager.RoleExistsAsync(SD.Role_Customer).GetAwaiter().GetResult())
            {
                _roleManager.CreateAsync(new IdentityRole(SD.Role_Customer)).GetAwaiter().GetResult();
            }
            if (!_roleManager.RoleExistsAsync(SD.Role_Seller).GetAwaiter().GetResult())
            {
                _roleManager.CreateAsync(new IdentityRole(SD.Role_Seller)).GetAwaiter().GetResult();
            }
            if (!_roleManager.RoleExistsAsync(SD.Role_Admin).GetAwaiter().GetResult())
            {
                _roleManager.CreateAsync(new IdentityRole(SD.Role_Admin)).GetAwaiter().GetResult();
            }

            // 3. Seed default Admin, Seller, and Buyer accounts
            var adminUser = _userManager.FindByEmailAsync("admin@popfetti.com").GetAwaiter().GetResult();
            if (adminUser == null)
            {
                var newAdmin = new ApplicationUser
                {
                    UserName = "admin@popfetti.com",
                    Email = "admin@popfetti.com",
                    FullName = "Popfetti Administrator",
                    Status = SD.User_Active,
                    EmailConfirmed = true,
                    CreatedAt = DateTime.UtcNow
                };

                var result = _userManager.CreateAsync(newAdmin, "Admin@123456").GetAwaiter().GetResult();
                if (result.Succeeded)
                {
                    _userManager.AddToRoleAsync(newAdmin, SD.Role_Admin).GetAwaiter().GetResult();
                }
            }

            var sellerUser = _userManager.FindByEmailAsync("seller@popfetti.com").GetAwaiter().GetResult();
            if (sellerUser == null)
            {
                sellerUser = new ApplicationUser
                {
                    UserName = "seller@popfetti.com",
                    Email = "seller@popfetti.com",
                    FullName = "MengZe Yan",
                    FirstName = "MengZe",
                    LastName = "Yan",
                    ShopName = "Mondo Vinyl Vault",
                    Status = SD.User_Active,
                    EmailConfirmed = true,
                    CreatedAt = DateTime.UtcNow
                };

                var result = _userManager.CreateAsync(sellerUser, "Admin@123456").GetAwaiter().GetResult();
                if (result.Succeeded)
                {
                    _userManager.AddToRoleAsync(sellerUser, SD.Role_Seller).GetAwaiter().GetResult();
                }
            }
            else if (string.IsNullOrEmpty(sellerUser.ShopName))
            {
                sellerUser.ShopName = "Mondo Vinyl Vault";
                _userManager.UpdateAsync(sellerUser).GetAwaiter().GetResult();
            }

            var buyerUser = _userManager.FindByEmailAsync("collector@popfetti.com").GetAwaiter().GetResult();
            if (buyerUser == null)
            {
                var newBuyer = new ApplicationUser
                {
                    UserName = "collector@popfetti.com",
                    Email = "collector@popfetti.com",
                    FullName = "Audiophile Collector",
                    Status = SD.User_Active,
                    EmailConfirmed = true,
                    CreatedAt = DateTime.UtcNow
                };

                var result = _userManager.CreateAsync(newBuyer, "Admin@123456").GetAwaiter().GetResult();
                if (result.Succeeded)
                {
                    _userManager.AddToRoleAsync(newBuyer, SD.Role_Buyer).GetAwaiter().GetResult();
                }
            }

            // Automatically assign unassigned products and orders to default seller
            if (sellerUser != null)
            {
                var unassignedVinyls = _db.MusicVinyls.Where(v => string.IsNullOrEmpty(v.SellerId)).ToList();
                if (unassignedVinyls.Any())
                {
                    foreach (var v in unassignedVinyls)
                    {
                        v.SellerId = sellerUser.Id;
                    }
                    _db.SaveChanges();
                }

                var unassignedOrders = _db.Orders.Where(o => string.IsNullOrEmpty(o.SellerId)).ToList();
                if (unassignedOrders.Any())
                {
                    foreach (var o in unassignedOrders)
                    {
                        o.SellerId = sellerUser.Id;
                    }
                    _db.SaveChanges();
                }

                var unassignedOrderItems = _db.OrderItems.Where(oi => string.IsNullOrEmpty(oi.SellerId)).ToList();
                if (unassignedOrderItems.Any())
                {
                    foreach (var oi in unassignedOrderItems)
                    {
                        oi.SellerId = sellerUser.Id;
                    }
                    _db.SaveChanges();
                }
            }

            // 4. Seed MusicVinylType (3 major disc categories)
            if (!_db.MusicVinylTypes.Any())
            {
                _db.MusicVinylTypes.AddRange(
                    new MusicVinylType
                    {
                        TypeName = "Studio Albums",
                        TypeCode = "ALBUM",
                        Description = "Full-length official studio albums & LP releases.",
                        SortOrder = 1
                    },
                    new MusicVinylType
                    {
                        TypeName = "EPs & Collectibles",
                        TypeCode = "EP",
                        Description = "Extended play records, rare editions & collectibles.",
                        SortOrder = 2
                    },
                    new MusicVinylType
                    {
                        TypeName = "Singles & Remixes",
                        TypeCode = "SINGLE",
                        Description = "Standalone singles, b-sides and remix cuts.",
                        SortOrder = 3
                    }
                );
                _db.SaveChanges();
            }

            // 5. Seed MusicGenre (base music genres)
            if (!_db.MusicGenres.Any())
            {
                _db.MusicGenres.AddRange(
                    new MusicGenre { GenreName = "Soundtrack", SortOrder = 1 },
                    new MusicGenre { GenreName = "Rock", SortOrder = 2 },
                    new MusicGenre { GenreName = "Pop", SortOrder = 3 },
                    new MusicGenre { GenreName = "Electronic", SortOrder = 4 },
                    new MusicGenre { GenreName = "Jazz", SortOrder = 5 },
                    new MusicGenre { GenreName = "Classical", SortOrder = 6 }
                );
                _db.SaveChanges();
            }

            // 6. Clean legacy vinyl descriptions (strip HTML tags and entities to clean English paragraphs)
            var vinylsWithHtml = _db.MusicVinyls
                .Where(v => v.Description != null && v.Description.Contains("<"))
                .ToList();

            if (vinylsWithHtml.Any())
            {
                foreach (var v in vinylsWithHtml)
                {
                    v.Description = TextSanitizer.StripHtml(v.Description);
                }
                _db.SaveChanges();
            }
        }
    }
}
