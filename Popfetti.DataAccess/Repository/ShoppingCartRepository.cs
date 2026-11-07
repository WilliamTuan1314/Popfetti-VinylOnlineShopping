// Author: Lihuan Teng (Checkout & Fulfillment Specialist) | ShoppingCart Entity Database Repository` |
using Popfetti.DataAccess.Data;
using Popfetti.DataAccess.Repository.IRepository;
using Popfetti.Models;

namespace Popfetti.DataAccess.Repository
{
    public class ShoppingCartRepository : Repository<ShoppingCart>, IShoppingCartRepository
    {
        private readonly ApplicationDbContext _db;

        public ShoppingCartRepository(ApplicationDbContext db) : base(db)
        {
            _db = db;
        }

        public void Update(ShoppingCart obj)
        {
            _db.ShoppingCarts.Update(obj);
        }
    }
}
