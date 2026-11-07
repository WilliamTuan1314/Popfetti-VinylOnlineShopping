// Author: Leyang Sun (Identity & Security Specialist) | Authentication Service Interface Contract` |
using System.Security.Claims;
using Popfetti.Models.ViewModels;

namespace Popfetti.Services.Interfaces
{
    public interface IAuthService
    {
        Task<(bool Succeeded, bool IsLockedOut, bool IsSuspended, string? ErrorMessage)> LoginAsync(string email, string password, bool rememberMe);
        Task<(bool Succeeded, IEnumerable<string>? Errors)> RegisterAsync(RegisterViewModel model);
        Task<(bool Succeeded, string Message)> SendVerificationCodeAsync(string? email, ClaimsPrincipal? currentUserPrincipal);
        Task<(bool Succeeded, string? ErrorMessage, IEnumerable<string>? Errors)> ForgotPasswordAsync(ForgotPasswordViewModel model);
        Task SignOutAsync();
        bool IsSignedIn(ClaimsPrincipal userPrincipal);
    }
}
