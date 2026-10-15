using Popfetti.Models;

namespace Popfetti.DataAccess.Repository.IRepository
{
    public interface IOrderItemRepository : IRepository<OrderItem>
    {
        void Update(OrderItem obj);
    }
}
