using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using SipatOnline.Identity.Application.Passwords;
using SipatOnline.Infrastructure.Persistence.Identity;
using SipatOnline.IntegrationTests.Support;

namespace SipatOnline.IntegrationTests.Identity;

/// <summary>
/// Hashing a password takes a good piece of a processor: the ones of a sheet go side by side, or hundreds of people
/// would outlast the request. Counted, not timed, so the machine's pace has no say. Needs no database.
/// </summary>
public sealed class PasswordHashingTests
{
    [Fact]
    public async Task A_sheet_is_hashed_side_by_side_and_leaves_a_processor_for_who_is_watching()
    {
        var hasher = new CountedHasher();
        await using var factory = new SipatOnlineApiFactory();
        await using var counted = factory.WithWebHostBuilder(host => host.ConfigureTestServices(services =>
            services.AddSingleton<IPasswordHasher<PlatformIdentityUser>>(hasher)));
        using var scope = counted.Services.CreateScope();
        var passwords = Enumerable.Range(0, 60).Select(index => $"Senha{index}").ToArray();

        var hashes = scope.ServiceProvider.GetRequiredService<IPasswordRules>().Hash(passwords);

        Assert.Equal(passwords.Select(password => $"#{password}"), hashes);
        var free = Math.Max(1, Environment.ProcessorCount - 1);
        Assert.InRange(hasher.MostAtOnce, Math.Min(2, free), free);
    }

    /// <summary>Takes a moment, as the real one does, and knows how many it was doing at the same time.</summary>
    private sealed class CountedHasher : IPasswordHasher<PlatformIdentityUser>
    {
        private readonly Lock counting = new();
        private int now;

        public int MostAtOnce { get; private set; }

        public string HashPassword(PlatformIdentityUser user, string password)
        {
            lock (counting) MostAtOnce = Math.Max(MostAtOnce, ++now);
            Thread.Sleep(20);
            lock (counting) now--;
            return $"#{password}";
        }

        public PasswordVerificationResult VerifyHashedPassword(PlatformIdentityUser user, string hashedPassword, string providedPassword) =>
            hashedPassword == $"#{providedPassword}" ? PasswordVerificationResult.Success : PasswordVerificationResult.Failed;
    }
}
