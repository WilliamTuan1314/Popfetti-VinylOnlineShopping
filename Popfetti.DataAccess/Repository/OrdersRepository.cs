// Author: Lihuan Teng (Checkout & Fulfillment Specialist) | Orders Master Entity Database Repository` |
using Popfetti.DataAccess.Data;
using Popfetti.DataAccess.Repository.IRepository;
using Popfetti.Models;

namespace Popfetti.DataAccess.Repository
{
    public class OrdersRepository : Repository<Orders>, IOrdersRepository
    {
        private readonly ApplicationDbContext _db;

        public OrdersRepository(ApplicationDbContext db) : base(db)
        {
            _db = db;
        }

        public void Update(Orders obj)
        {
            _db.Orders.Update(obj);
        }

        public void UpdateStatus(long id, string orderStatus, string? trackingNumber = null, string? carrier = null)
        {
            var orderFromDb = _db.Orders.FirstOrDefault(u => u.Id == id);
            if (orderFromDb != null)
            {
                orderFromDb.Status = orderStatus;
                if (!string.IsNullOrEmpty(trackingNumber))
                {
                    orderFromDb.TrackingNumber = trackingNumber;
                }
                if (!string.IsNullOrEmpty(carrier))
                {
                    orderFromDb.Carrier = carrier;
                }
                if (orderStatus == "Shipped")
                {
                    orderFromDb.ShipTime = DateTime.UtcNow;
                }
            }
        }
    }
}
