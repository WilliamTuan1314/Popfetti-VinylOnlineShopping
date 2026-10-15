using Popfetti.DataAccess.Data;
using Popfetti.DataAccess.Repository.IRepository;
using Popfetti.Models;

namespace Popfetti.DataAccess.Repository
{
    public class MusicVinylTypeRepository : Repository<MusicVinylType>, IMusicVinylTypeRepository
    {
        private readonly ApplicationDbContext _db;

        public MusicVinylTypeRepository(ApplicationDbContext db) : base(db)
        {
            _db = db;
        }

        public void Update(MusicVinylType obj)
        {
            _db.MusicVinylTypes.Update(obj);
        }
    }
}
