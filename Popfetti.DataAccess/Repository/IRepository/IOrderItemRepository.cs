// Author: Lihuan Teng (Checkout & Fulfillment Specialist) | OrderItem Repository Interface Contract` |
using Popfetti.Models;

namespace Popfetti.DataAccess.Repository.IRepository
{
    public interface IOrderItemRepository : IRepository<OrderItem>
    {
        void Update(OrderItem obj);
    }
}
