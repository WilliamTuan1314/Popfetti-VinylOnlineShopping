using Popfetti.Models;

namespace Popfetti.DataAccess.Repository.IRepository
{
    public interface ISysBannerRepository : IRepository<SysBanner>
    {
        void Update(SysBanner obj);
    }
}
