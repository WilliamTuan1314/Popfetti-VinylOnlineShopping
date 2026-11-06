using Popfetti.Models;
// Author: MengZe Yan (Storefront UI & Catalog Specialist)
namespace Popfetti.DataAccess.Repository.IRepository
{
    public interface IMusicVinylTypeRepository : IRepository<MusicVinylType>
    {
        void Update(MusicVinylType obj);
    }
}
