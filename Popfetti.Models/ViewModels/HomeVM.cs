using System.Text.Json;
// Author: MengZe Yan (Storefront UI & Catalog Specialist)
namespace Popfetti.Models.ViewModels
{
    public static class VinylImageHelper
    {
        public static string GetPrimaryImage(MusicVinyl vinyl)
        {
            if (!string.IsNullOrWhiteSpace(vinyl.CoverImage))
            {
                return NormalizeUrl(vinyl.CoverImage);
            }
            var images = GetGalleryImages(vinyl);
            return images.FirstOrDefault() ?? "https://mondoshop.com/cdn/shop/files/Record_Shop_Homepage-Hero_1920x1080_1_1920x640_crop_center.progressive.jpg?v=1619629172";
        }

        public static string GetSecondaryHoverImage(MusicVinyl vinyl)
        {
            var images = GetGalleryImages(vinyl);
            if (images.Count >= 2 && !string.IsNullOrWhiteSpace(images[1]))
            {
                return NormalizeUrl(images[1]);
            }
            return GetPrimaryImage(vinyl);
        }

        public static string? GetTertiaryImage(MusicVinyl vinyl)
        {
            var images = GetGalleryImages(vinyl);
            if (images.Count >= 3 && !string.IsNullOrWhiteSpace(images[2]))
            {
                return NormalizeUrl(images[2]);
            }
            return null;
        }

        public static List<string> GetGalleryImages(MusicVinyl vinyl)
        {
            var result = new List<string>();
            if (!string.IsNullOrWhiteSpace(vinyl.DetailImages))
            {
                try
                {
                    var parsed = JsonSerializer.Deserialize<List<string>>(vinyl.DetailImages);
                    if (parsed != null)
                    {
                        foreach (var url in parsed.Where(u => !string.IsNullOrWhiteSpace(u)))
                        {
                            result.Add(NormalizeUrl(url));
                        }
                    }
                }
                catch
                {
                    // Ignore malformed JSON
                }
            }

            if (!string.IsNullOrWhiteSpace(vinyl.CoverImage))
            {
                var normCover = NormalizeUrl(vinyl.CoverImage);
                if (!result.Contains(normCover))
                {
                    result.Insert(0, normCover);
                }
            }

            return result;
        }

        public static List<string> GetTagList(MusicVinyl vinyl)
        {
            if (string.IsNullOrWhiteSpace(vinyl.SpecialEditionTag))
                return new List<string>();

            return vinyl.SpecialEditionTag
                .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();
        }

        public static string NormalizeUrl(string url)
        {
            if (string.IsNullOrWhiteSpace(url)) return string.Empty;
            var trimmed = url.Trim();
            if (trimmed.StartsWith("//"))
                return "https:" + trimmed;
            return trimmed;
        }
    }

    public class HomeVM
    {
        public SysBanner? SpotlightBanner { get; set; }
        public MusicVinyl? SpotlightVinyl { get; set; }
        public List<MusicVinyl> NewReleases { get; set; } = new();
        public List<MusicVinyl> Essentials { get; set; } = new();
        public List<MusicVinyl> StaffPicks { get; set; } = new();
        public Dictionary<int, int> TypeCounts { get; set; } = new();
        public int TotalVinylCount { get; set; }
    }
}
