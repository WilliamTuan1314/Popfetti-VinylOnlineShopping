using Popfetti.DataAccess.Data;
using Popfetti.DataAccess.Repository.IRepository;
using Popfetti.Models;

namespace Popfetti.DataAccess.Repository
{
    public class MusicVinylRepository : Repository<MusicVinyl>, IMusicVinylRepository
    {
        private readonly ApplicationDbContext _db;

        public MusicVinylRepository(ApplicationDbContext db) : base(db)
        {
            _db = db;
        }

        public void Update(MusicVinyl obj)
        {
            var objFromDb = _db.MusicVinyls.FirstOrDefault(u => u.Id == obj.Id);
            if (objFromDb != null)
            {
                objFromDb.Title = obj.Title;
                objFromDb.Price = obj.Price;
                objFromDb.Stock = obj.Stock;
                objFromDb.OriginLocation = obj.OriginLocation;
                objFromDb.Composer = obj.Composer;
                objFromDb.Label = obj.Label;
                objFromDb.Property = obj.Property;
                objFromDb.Artist = obj.Artist;
                objFromDb.SpecialEditionTag = obj.SpecialEditionTag;
                objFromDb.Description = obj.Description;
                objFromDb.TypeId = obj.TypeId;
                objFromDb.GenreId = obj.GenreId;
                objFromDb.Tracklist = obj.Tracklist;
                objFromDb.Status = obj.Status;
                objFromDb.AuditStatus = obj.AuditStatus;
                objFromDb.AuditReason = obj.AuditReason;

                if (obj.CoverImage != null)
                {
                    objFromDb.CoverImage = obj.CoverImage;
                }
                if (obj.DetailImages != null)
                {
                    objFromDb.DetailImages = obj.DetailImages;
                }
                if (obj.PreviewAudioUrl != null)
                {
                    objFromDb.PreviewAudioUrl = obj.PreviewAudioUrl;
                }
                if (obj.PublishTime != null)
                {
                    objFromDb.PublishTime = obj.PublishTime;
                }
            }
        }
    }
}
