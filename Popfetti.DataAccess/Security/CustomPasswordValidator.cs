using Microsoft.AspNetCore.Identity;

namespace Popfetti.DataAccess.Security
{
    /// <summary>
    /// Custom password validator enforcing robust security policies:
    /// 1. Length constraint: 8 to 20 characters (strictly max 20 characters)
    /// 2. Complexity requirement: must include uppercase, lowercase, numbers, and special characters (e.g. @$!%*?&_#)
    /// 3. Whitespace constraint: strictly prohibits any spaces or whitespace characters
    /// </summary>
    public class CustomPasswordValidator<TUser> : IPasswordValidator<TUser> where TUser : class
    {
        public const string StandardErrorMessage = "Password must be 8-20 characters long, include uppercase and lowercase letters, numbers, special characters, and must not contain any spaces.";

        public Task<IdentityResult> ValidateAsync(UserManager<TUser> manager, TUser user, string? password)
        {
            if (string.IsNullOrEmpty(password))
            {
                return Task.FromResult(IdentityResult.Failed(new IdentityError
                {
                    Code = "PasswordEmpty",
                    Description = "Password cannot be empty."
                }));
            }

            // 1. Prohibit any whitespace characters in password
            if (password.Any(char.IsWhiteSpace))
            {
                return Task.FromResult(IdentityResult.Failed(new IdentityError
                {
                    Code = "PasswordContainsWhitespace",
                    Description = StandardErrorMessage
                }));
            }

            // 2. Length must be between 8 and 20 characters (max 20)
            if (password.Length < 8 || password.Length > 20)
            {
                return Task.FromResult(IdentityResult.Failed(new IdentityError
                {
                    Code = "PasswordLengthInvalid",
                    Description = StandardErrorMessage
                }));
            }

            // 3. Complexity requirement: must contain uppercase, lowercase, digit, and special character
            bool hasUpper = password.Any(char.IsUpper);
            bool hasLower = password.Any(char.IsLower);
            bool hasDigit = password.Any(char.IsDigit);
            bool hasSpecial = password.Any(ch => !char.IsLetterOrDigit(ch));

            if (!hasUpper || !hasLower || !hasDigit || !hasSpecial)
            {
                return Task.FromResult(IdentityResult.Failed(new IdentityError
                {
                    Code = "PasswordComplexityFailed",
                    Description = StandardErrorMessage
                }));
            }

            return Task.FromResult(IdentityResult.Success);
        }
    }
}
