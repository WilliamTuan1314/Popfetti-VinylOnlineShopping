namespace Popfetti.Models.ViewModels
// Author: MengZe Yan (Storefront UI & Catalog Specialist)
{
    public class ProductDetailVM
    {
        public MusicVinyl Vinyl { get; set; } = null!;
        public List<string> GalleryImages { get; set; } = new();
        public List<string> Tags { get; set; } = new();
        public List<Review> Reviews { get; set; } = new();
        public double AverageRating { get; set; }
        public int TotalReviews { get; set; }
        public List<MusicVinyl> RelatedVinyls { get; set; } = new();
    }
}
