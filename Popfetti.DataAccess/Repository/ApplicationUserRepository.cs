// Author: Leyang Sun (Identity & Security Specialist) | ApplicationUser Entity Database Repository` |
using Popfetti.DataAccess.Data;
using Popfetti.DataAccess.Repository.IRepository;
using Popfetti.Models;

namespace Popfetti.DataAccess.Repository
{
    public class ApplicationUserRepository : Repository<ApplicationUser>, IApplicationUserRepository
    {
        private readonly ApplicationDbContext _db;

        public ApplicationUserRepository(ApplicationDbContext db) : base(db)
        {
            _db = db;
        }

        public void Update(ApplicationUser obj)
        {
            _db.Users.Update(obj);
        }
    }
}
