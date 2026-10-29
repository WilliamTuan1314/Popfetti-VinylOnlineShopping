namespace Popfetti.Models.ViewModels
// Author: MengZe Yan (Storefront UI & Catalog Specialist)
{
    public class FacetOption<T>
    {
        public T Value { get; set; } = default!;
        public string Label { get; set; } = string.Empty;
        public int Count { get; set; }
        public bool IsSelected { get; set; }
    }

    public class CollectionVM
    {
        public string CollectionSlug { get; set; } = "all-music";
        public string CollectionTitle { get; set; } = "ALL MUSIC";
        public string CollectionEyebrow { get; set; } = "POPFETTI RECORD SHOP";
        public string CollectionSubtitle { get; set; } = "Explore our full catalog of limited edition soundtracks, studio albums, EPs, and exclusive colored vinyl pressings.";
        public string HeaderImageUrl { get; set; } = "https://mondoshop.com/cdn/shop/collections/NewSite_Headers_0000_Music_1920x640_crop_center.progressive.jpg?v=1700095470";

        // Category Section Page helper: true when on albums, eps, singles (the 3 semicircular discs)
        public bool IsCategorySectionPage => CollectionSlug == "albums" || CollectionSlug == "eps" || CollectionSlug == "singles";

        // Products & Pagination
        public List<MusicVinyl> Products { get; set; } = new();
        public int TotalMatchingCount { get; set; }
        public int CurrentPage { get; set; } = 1;
        public int PageSize { get; set; } = 24;
        public int TotalPages => PageSize > 0 ? (int)Math.Ceiling((double)TotalMatchingCount / PageSize) : 1;

        // Retained Sidebar Filter Active Values (Strictly 6 for Category Pages, 7 for All Musics / Non-Category Pages)
        public string? StockStatus { get; set; } // "in-stock", "sold-out"
        public int? TypeId { get; set; }         // 1=Albums, 2=EPs, 3=Singles
        public int? GenreId { get; set; }        // 1..6
        public string? Artist { get; set; }
        public string? Composer { get; set; }
        public string? Property { get; set; }
        public string? Label { get; set; }

        // Search & Sort
        public string? SearchKeyword { get; set; }
        public string SortBy { get; set; } = "featured";

        // Retained Sidebar Facet Lists with Dynamic Counts
        public int InStockCount { get; set; }
        public int SoldOutCount { get; set; }
        public List<FacetOption<int>> TypeFacets { get; set; } = new();
        public List<FacetOption<int>> GenreFacets { get; set; } = new();
        public List<FacetOption<string>> ArtistFacets { get; set; } = new();
        public List<FacetOption<string>> ComposerFacets { get; set; } = new();
        public List<FacetOption<string>> PropertyFacets { get; set; } = new();
        public List<FacetOption<string>> LabelFacets { get; set; } = new();

        public bool HasActiveFilters =>
            !string.IsNullOrWhiteSpace(StockStatus) ||
            (!IsCategorySectionPage && TypeId.HasValue) ||
            GenreId.HasValue ||
            !string.IsNullOrWhiteSpace(Artist) ||
            !string.IsNullOrWhiteSpace(Composer) ||
            !string.IsNullOrWhiteSpace(Property) ||
            !string.IsNullOrWhiteSpace(Label) ||
            !string.IsNullOrWhiteSpace(SearchKeyword);
    }
}
