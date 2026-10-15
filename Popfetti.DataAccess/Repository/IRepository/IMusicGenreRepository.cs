using Popfetti.Models;

namespace Popfetti.DataAccess.Repository.IRepository
{
    public interface IMusicGenreRepository : IRepository<MusicGenre>
    {
        void Update(MusicGenre obj);
    }
}
