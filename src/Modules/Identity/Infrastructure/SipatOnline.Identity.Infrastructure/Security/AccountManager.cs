using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using SipatOnline.Infrastructure.Persistence.Identity;

namespace SipatOnline.Identity.Infrastructure.Security;

/// <summary>
/// The accounts as ASP.NET Identity keeps them, with each password checked in its turn (<see cref="PasswordTurns"/>). The
/// turn is of the check alone: a wrong password written on a row that an import holds waits without keeping anybody else
/// from signing in. What the framework's own class asks for comes from <paramref name="services"/>, which it takes too.
/// </summary>
internal sealed class AccountManager(IServiceProvider services) : UserManager<PlatformIdentityUser>(
    services.GetRequiredService<IUserStore<PlatformIdentityUser>>(),
    services.GetRequiredService<IOptions<IdentityOptions>>(),
    services.GetRequiredService<IPasswordHasher<PlatformIdentityUser>>(),
    services.GetServices<IUserValidator<PlatformIdentityUser>>(),
    services.GetServices<IPasswordValidator<PlatformIdentityUser>>(),
    services.GetRequiredService<ILookupNormalizer>(),
    services.GetRequiredService<IdentityErrorDescriber>(),
    services,
    services.GetRequiredService<ILogger<UserManager<PlatformIdentityUser>>>())
{
    private readonly IHttpContextAccessor http = services.GetRequiredService<IHttpContextAccessor>();

    // who gave up leaves the line; what is written after the check is not cut short
    protected override Task<PasswordVerificationResult> VerifyPasswordAsync(
        IUserPasswordStore<PlatformIdentityUser> store, PlatformIdentityUser user, string password) =>
        PasswordTurns.TakeAsync(() => base.VerifyPasswordAsync(store, user, password), http.HttpContext?.RequestAborted ?? CancellationToken.None);
}
