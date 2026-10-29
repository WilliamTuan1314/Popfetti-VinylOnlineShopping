using System.Security.Claims;
using Popfetti.Models.ViewModels;
// Author: MengZe Yan (Storefront UI & Catalog Specialist)
namespace Popfetti.Services.Interfaces
{
    public interface IVinylService
    {
        HomeVM GetHomeViewModel();

        CollectionVM GetCollectionViewModel(
            string category,
            string? stockStatus,
            int? typeId,
            int? genreId,
            string? artist,
            string? composer,
            string? property,
            string? label,
            string? q,
            string sortBy,
            int page);

        ProductDetailVM? GetVinylDetails(long id);

        Task<SellerDashboardVM> GetSellerDashboardAsync(ClaimsPrincipal sellerPrincipal);

        Task<SellerCatalogVM> GetSellerCatalogAsync(
            ClaimsPrincipal sellerPrincipal,
            string? q,
            string status,
            int? genreId,
            int? typeId,
            int page,
            int pageSize);

        Task<object> GetVinylForEditAsync(ClaimsPrincipal sellerPrincipal, long id);

        Task<object> SaveVinylAsync(ClaimsPrincipal sellerPrincipal, SellerCreateEditVinylVM model);

        Task<object> ToggleVinylStatusAsync(ClaimsPrincipal sellerPrincipal, long id, string status);

        Task<object> DeleteVinylAsync(ClaimsPrincipal sellerPrincipal, long id);
    }
}
