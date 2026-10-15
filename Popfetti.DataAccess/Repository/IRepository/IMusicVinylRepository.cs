using Popfetti.Models;

namespace Popfetti.DataAccess.Repository.IRepository
{
    public interface IMusicVinylRepository : IRepository<MusicVinyl>
    {
        void Update(MusicVinyl obj);
    }
}
