using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Popfetti.Models;

namespace Popfetti.DataAccess.Data
{
    public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
        }

        public DbSet<MusicVinylType> MusicVinylTypes { get; set; }
        public DbSet<MusicGenre> MusicGenres { get; set; }
        public DbSet<MusicVinyl> MusicVinyls { get; set; }
        public DbSet<ShoppingCart> ShoppingCarts { get; set; }
        public DbSet<UserAddress> UserAddresses { get; set; }
        public DbSet<Orders> Orders { get; set; }
        public DbSet<OrderItem> OrderItems { get; set; }
        public DbSet<Review> Reviews { get; set; }
        public DbSet<SysBanner> SysBanners { get; set; }

        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);

            // 1. ShoppingCart composite unique index (prevents duplicate entries for the same vinyl per user)
            builder.Entity<ShoppingCart>()
                .HasIndex(sc => new { sc.ApplicationUserId, sc.VinylId })
                .IsUnique();

            // 2. Configure MusicVinyl foreign key relationships and delete behaviors
            builder.Entity<MusicVinyl>()
                .HasOne(v => v.Seller)
                .WithMany()
                .HasForeignKey(v => v.SellerId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<MusicVinyl>()
                .HasOne(v => v.VinylType)
                .WithMany()
                .HasForeignKey(v => v.TypeId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<MusicVinyl>()
                .HasOne(v => v.Genre)
                .WithMany()
                .HasForeignKey(v => v.GenreId)
                .OnDelete(DeleteBehavior.Restrict);

            // 3. Configure Orders foreign key relationships
            builder.Entity<Orders>()
                .HasOne(o => o.Buyer)
                .WithMany()
                .HasForeignKey(o => o.BuyerId)
                .OnDelete(DeleteBehavior.Restrict);

            // 4. Configure OrderItem foreign key relationships (avoids cascade cycles)
            builder.Entity<OrderItem>()
                .HasOne(oi => oi.Order)
                .WithMany(o => o.OrderItems)
                .HasForeignKey(oi => oi.OrderId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.Entity<OrderItem>()
                .HasOne(oi => oi.Vinyl)
                .WithMany()
                .HasForeignKey(oi => oi.VinylId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<OrderItem>()
                .HasOne(oi => oi.Seller)
                .WithMany()
                .HasForeignKey(oi => oi.SellerId)
                .OnDelete(DeleteBehavior.Restrict);

            // 5. Configure Review foreign key relationships
            builder.Entity<Review>()
                .HasOne(r => r.Order)
                .WithMany()
                .HasForeignKey(r => r.OrderId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<Review>()
                .HasOne(r => r.Vinyl)
                .WithMany()
                .HasForeignKey(r => r.VinylId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<Review>()
                .HasOne(r => r.User)
                .WithMany()
                .HasForeignKey(r => r.UserId)
                .OnDelete(DeleteBehavior.Restrict);

            // 6. Configure SysBanner foreign key relationships
            builder.Entity<SysBanner>()
                .HasOne(sb => sb.Vinyl)
                .WithMany()
                .HasForeignKey(sb => sb.VinylId)
                .OnDelete(DeleteBehavior.SetNull);

            // 7. Configure UserAddress foreign key relationships
            builder.Entity<UserAddress>()
                .HasOne(ua => ua.User)
                .WithMany()
                .HasForeignKey(ua => ua.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            // 8. Explicitly configure decimal precision
            builder.Entity<MusicVinyl>()
                .Property(v => v.Price)
                .HasPrecision(18, 2);

            builder.Entity<Orders>()
                .Property(o => o.TotalAmount)
                .HasPrecision(18, 2);

            builder.Entity<Orders>()
                .Property(o => o.ShippingFee)
                .HasPrecision(18, 2);

            builder.Entity<OrderItem>()
                .Property(oi => oi.PriceSnapshot)
                .HasPrecision(18, 2);

            builder.Entity<OrderItem>()
                .Property(oi => oi.Subtotal)
                .HasPrecision(18, 2);
        }
    }
}
