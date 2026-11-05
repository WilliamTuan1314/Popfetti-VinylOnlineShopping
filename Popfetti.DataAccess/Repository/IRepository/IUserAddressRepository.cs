// Author: Leyang Sun (Identity & Security Specialist) | UserAddress Repository Interface Contract` |
using Popfetti.Models;

namespace Popfetti.DataAccess.Repository.IRepository
{
    public interface IUserAddressRepository : IRepository<UserAddress>
    {
        void Update(UserAddress obj);
    }
}
