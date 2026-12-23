using Microsoft.AspNetCore.Identity;

namespace SipatOnline.Infrastructure.Identity;

/// <summary>What the platform starts with is not left half done: a refusal of ASP.NET Identity stops the start and says why.</summary>
public static class IdentityOutcome
{
    /// <param name="failed">What could not be done, for the message.</param>
    public static void OrThrow(this IdentityResult result, string failed)
    {
        if (!result.Succeeded) throw new InvalidOperationException($"{failed}: {string.Join(',', result.Errors.Select(error => error.Code))}.");
    }
}
