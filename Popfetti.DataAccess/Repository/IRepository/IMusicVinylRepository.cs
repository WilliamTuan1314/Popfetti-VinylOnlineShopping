using Popfetti.Models;
// Author: MengZe Yan (Storefront UI & Catalog Specialist)
namespace Popfetti.DataAccess.Repository.IRepository
{
    public interface IMusicVinylRepository : IRepository<MusicVinyl>
    {
        void Update(MusicVinyl obj);
    }
}
