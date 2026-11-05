// Author: Leyang Sun (Identity & Security Specialist) | User Profile Service Interface Contract` |
using System.Security.Claims;
using Popfetti.Models.ViewModels;

namespace Popfetti.Services.Interfaces
{
    public interface IUserService
    {
        Task<ProfileViewModel?> GetProfileAsync(ClaimsPrincipal userPrincipal, string? tab);
        Task<(bool Succeeded, string Message, string? AvatarUrl, string? DisplayName, string? ShopName, string? ErrorMessage)> UpdateProfileAsync(ClaimsPrincipal userPrincipal, ProfileViewModel model, string webRootPath);
        Task<(bool Succeeded, string Message, string? ErrorMessage)> ChangePasswordAsync(ClaimsPrincipal userPrincipal, ChangePasswordViewModel model);
        Task<AddressListViewModel> GetAddressListAsync(ClaimsPrincipal userPrincipal);
        Task<(bool Succeeded, string? ErrorMessage)> AddAddressAsync(ClaimsPrincipal userPrincipal, AddressViewModel? newAddress, AddressViewModel? model);
        Task<(bool Succeeded, string? ErrorMessage)> UpdateAddressAsync(ClaimsPrincipal userPrincipal, AddressViewModel model);
        Task<bool> SetDefaultAddressAsync(ClaimsPrincipal userPrincipal, long addressId);
        Task<bool> DeleteAddressAsync(ClaimsPrincipal userPrincipal, long addressId);
    }
}
