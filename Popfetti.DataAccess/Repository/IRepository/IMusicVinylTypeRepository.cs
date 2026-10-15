using Popfetti.Models;

namespace Popfetti.DataAccess.Repository.IRepository
{
    public interface IMusicVinylTypeRepository : IRepository<MusicVinylType>
    {
        void Update(MusicVinylType obj);
    }
}
