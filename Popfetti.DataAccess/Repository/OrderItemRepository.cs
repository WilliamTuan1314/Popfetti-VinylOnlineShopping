// Author: Lihuan Teng (Checkout & Fulfillment Specialist) | OrderItem Detail Entity Database Repository` |
using Popfetti.DataAccess.Data;
using Popfetti.DataAccess.Repository.IRepository;
using Popfetti.Models;

namespace Popfetti.DataAccess.Repository
{
    public class OrderItemRepository : Repository<OrderItem>, IOrderItemRepository
    {
        private readonly ApplicationDbContext _db;

        public OrderItemRepository(ApplicationDbContext db) : base(db)
        {
            _db = db;
        }

        public void Update(OrderItem obj)
        {
            _db.OrderItems.Update(obj);
        }
    }
}
