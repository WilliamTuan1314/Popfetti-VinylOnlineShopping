namespace Popfetti.DataAccess.Repository.IRepository
{
    public interface IUnitOfWork
    {
        IMusicVinylRepository MusicVinyl { get; }
        IShoppingCartRepository ShoppingCart { get; }
        IOrdersRepository Orders { get; }
        IOrderItemRepository OrderItem { get; }
        IApplicationUserRepository ApplicationUser { get; }
        IReviewRepository Review { get; }
        ISysBannerRepository SysBanner { get; }
        IMusicVinylTypeRepository MusicVinylType { get; }
        IMusicGenreRepository MusicGenre { get; }
        IUserAddressRepository UserAddress { get; }

        void Save();
        Task SaveAsync();
    }
}
