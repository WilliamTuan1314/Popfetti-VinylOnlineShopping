using Popfetti.DataAccess.Data;
using Popfetti.DataAccess.Repository.IRepository;

namespace Popfetti.DataAccess.Repository
{
    public class UnitOfWork : IUnitOfWork
    {
        private readonly ApplicationDbContext _db;

        public IMusicVinylRepository MusicVinyl { get; private set; }
        public IShoppingCartRepository ShoppingCart { get; private set; }
        public IOrdersRepository Orders { get; private set; }
        public IOrderItemRepository OrderItem { get; private set; }
        public IApplicationUserRepository ApplicationUser { get; private set; }
        public IReviewRepository Review { get; private set; }
        public ISysBannerRepository SysBanner { get; private set; }
        public IMusicVinylTypeRepository MusicVinylType { get; private set; }
        public IMusicGenreRepository MusicGenre { get; private set; }
        public IUserAddressRepository UserAddress { get; private set; }

        public UnitOfWork(ApplicationDbContext db)
        {
            _db = db;
            MusicVinyl = new MusicVinylRepository(_db);
            ShoppingCart = new ShoppingCartRepository(_db);
            Orders = new OrdersRepository(_db);
            OrderItem = new OrderItemRepository(_db);
            ApplicationUser = new ApplicationUserRepository(_db);
            Review = new ReviewRepository(_db);
            SysBanner = new SysBannerRepository(_db);
            MusicVinylType = new MusicVinylTypeRepository(_db);
            MusicGenre = new MusicGenreRepository(_db);
            UserAddress = new UserAddressRepository(_db);
        }

        public void Save()
        {
            _db.SaveChanges();
        }

        public async Task SaveAsync()
        {
            await _db.SaveChangesAsync();
        }
    }
}
