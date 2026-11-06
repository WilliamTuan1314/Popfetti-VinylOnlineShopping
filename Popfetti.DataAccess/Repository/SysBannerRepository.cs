using Popfetti.DataAccess.Data;
using Popfetti.DataAccess.Repository.IRepository;
using Popfetti.Models;
// ★ Jin Jiayi Core Contribution:
// Implements the system banner repository using Entity Framework Core.
// Provides data access operations for SysBanner entities.
namespace Popfetti.DataAccess.Repository
{
    // Implements the banner repository interface and inherits common CRUD operations
    // from the generic Repository<SysBanner> base class.
    public class SysBannerRepository : Repository<SysBanner>, ISysBannerRepository
    {
        // Holds the application's database context for banner-specific database operations.
        private readonly ApplicationDbContext _db;

        // Initializes the repository with the application database context.
        // Passes the context to the base repository and stores it for banner-specific operations.
        public SysBannerRepository(ApplicationDbContext db) : base(db)
        {
            _db = db;
        }

        // Marks the specified banner entity as modified in the database context.
        // The changes are persisted when the unit of work saves the database context.
        public void Update(SysBanner obj)
        {
            _db.SysBanners.Update(obj);
        }
    }
}
