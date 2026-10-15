using Popfetti.DataAccess.Data;
using Popfetti.DataAccess.Repository.IRepository;
using Popfetti.Models;

namespace Popfetti.DataAccess.Repository
{
    public class SysBannerRepository : Repository<SysBanner>, ISysBannerRepository
    {
        private readonly ApplicationDbContext _db;

        public SysBannerRepository(ApplicationDbContext db) : base(db)
        {
            _db = db;
        }

        public void Update(SysBanner obj)
        {
            _db.SysBanners.Update(obj);
        }
    }
}
