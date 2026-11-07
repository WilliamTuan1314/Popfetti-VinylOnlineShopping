// Author: Lihuan Teng (Checkout & Fulfillment Specialist) | ShoppingCart Repository Interface Contract` |
using Popfetti.Models;

namespace Popfetti.DataAccess.Repository.IRepository
{
    public interface IShoppingCartRepository : IRepository<ShoppingCart>
    {
        void Update(ShoppingCart obj);
    }
}
