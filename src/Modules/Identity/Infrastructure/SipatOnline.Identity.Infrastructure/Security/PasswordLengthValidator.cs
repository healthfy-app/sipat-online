using Microsoft.AspNetCore.Identity;
using SipatOnline.Identity.Application;
using SipatOnline.Identity.Domain.Users;
using SipatOnline.Infrastructure.Persistence.Identity;

namespace SipatOnline.Identity.Infrastructure.Security;

/// <summary>
/// The rule of the platform (<see cref="PasswordLength"/>) where ASP.NET Identity weighs every password someone chooses: of
/// a new account, in place of another, by the link of a forgotten one, and in the sheet (<see cref="IdentityPasswordRules"/>).
/// </summary>
public sealed class PasswordLengthValidator : IPasswordValidator<PlatformIdentityUser>
{
    /// <summary>The stores know a refused password by a code that starts with "Password", as the ones of ASP.NET Identity do.</summary>
    private static readonly IdentityError Refused = new() { Code = nameof(PasswordLength), Description = IdentityErrors.WeakPassword.Message };

    public Task<IdentityResult> ValidateAsync(UserManager<PlatformIdentityUser> manager, PlatformIdentityUser user, string? password) =>
        Task.FromResult(PasswordLength.Fits(password) ? IdentityResult.Success : IdentityResult.Failed(Refused));
}
