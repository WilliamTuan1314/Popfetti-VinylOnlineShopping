// Author: Lihuan Teng (Checkout & Fulfillment Specialist) | Orders Repository Interface Contract` |
using Popfetti.Models;

namespace Popfetti.DataAccess.Repository.IRepository
{
    public interface IOrdersRepository : IRepository<Orders>
    {
        void Update(Orders obj);
        void UpdateStatus(long id, string orderStatus, string? trackingNumber = null, string? carrier = null);
    }
}
