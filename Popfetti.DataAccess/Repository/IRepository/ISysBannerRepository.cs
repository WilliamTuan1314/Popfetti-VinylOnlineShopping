using Popfetti.Models;

namespace Popfetti.DataAccess.Repository.IRepository
{
    // ★ Jin Jiayi Core Contribution:
    // Defines the repository contract for system banner data access.
    // Inherits common repository operations for SysBanner entities
    // and declares a banner-specific update operation.
    public interface ISysBannerRepository : IRepository<SysBanner>
    {
        // Marks the specified banner entity for update.
        // The changes are persisted when the unit of work saves the database context.
        void Update(SysBanner obj);
    }
}
