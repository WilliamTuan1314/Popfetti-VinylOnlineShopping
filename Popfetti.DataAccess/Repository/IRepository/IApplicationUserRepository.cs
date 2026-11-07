// Author: Leyang Sun (Identity & Security Specialist) | ApplicationUser Repository Interface Contract` |
using Popfetti.Models;

namespace Popfetti.DataAccess.Repository.IRepository
{
    public interface IApplicationUserRepository : IRepository<ApplicationUser>
    {
        void Update(ApplicationUser obj);
    }
}
