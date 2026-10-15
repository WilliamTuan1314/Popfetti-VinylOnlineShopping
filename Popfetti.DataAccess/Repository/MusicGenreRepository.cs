using Popfetti.DataAccess.Data;
using Popfetti.DataAccess.Repository.IRepository;
using Popfetti.Models;

namespace Popfetti.DataAccess.Repository
{
    public class MusicGenreRepository : Repository<MusicGenre>, IMusicGenreRepository
    {
        private readonly ApplicationDbContext _db;

        public MusicGenreRepository(ApplicationDbContext db) : base(db)
        {
            _db = db;
        }

        public void Update(MusicGenre obj)
        {
            _db.MusicGenres.Update(obj);
        }
    }
}
