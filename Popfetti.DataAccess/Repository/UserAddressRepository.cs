// Author: Leyang Sun (Identity & Security Specialist) | UserAddress Entity Database Repository` |
using Popfetti.DataAccess.Data;
using Popfetti.DataAccess.Repository.IRepository;
using Popfetti.Models;

namespace Popfetti.DataAccess.Repository
{
    public class UserAddressRepository : Repository<UserAddress>, IUserAddressRepository
    {
        private readonly ApplicationDbContext _db;

        public UserAddressRepository(ApplicationDbContext db) : base(db)
        {
            _db = db;
        }

        public void Update(UserAddress obj)
        {
            _db.UserAddresses.Update(obj);
        }
    }
}
