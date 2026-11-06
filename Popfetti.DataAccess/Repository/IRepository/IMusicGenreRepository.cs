using Popfetti.Models;
// Author: MengZe Yan (Storefront UI & Catalog Specialist)
namespace Popfetti.DataAccess.Repository.IRepository
{
    public interface IMusicGenreRepository : IRepository<MusicGenre>
    {
        void Update(MusicGenre obj);
    }
}
