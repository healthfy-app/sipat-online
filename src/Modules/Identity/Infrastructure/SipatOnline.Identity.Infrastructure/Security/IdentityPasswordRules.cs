using Microsoft.AspNetCore.Identity;
using SipatOnline.Identity.Application.Passwords;
using SipatOnline.Infrastructure.Persistence.Identity;

namespace SipatOnline.Identity.Infrastructure.Security;

/// <summary>
/// The passwords as ASP.NET Identity keeps them: its validators and its hasher. Both read the password, not the account,
/// so a blank account stands for whoever it is. Hashing and checking run in parallel: one by one, a sheet of hundreds of
/// people outlasts the request.
/// </summary>
public sealed class IdentityPasswordRules(UserManager<PlatformIdentityUser> users) : IPasswordRules
{
    // hashing a password takes a good piece of a processor: when a whole auditorium signs up at once, it must leave some
    // for who is watching the videos
    private static readonly SemaphoreSlim Hashing = new(Math.Max(1, Environment.ProcessorCount - 1));

    public async Task<bool> AcceptsAsync(string password)
    {
        var account = new PlatformIdentityUser();
        foreach (var validator in users.PasswordValidators)
        {
            if (!(await validator.ValidateAsync(users, account, password)).Succeeded) return false;
        }

        return true;
    }

    public IReadOnlyList<string> Hash(IReadOnlyList<string> passwords)
    {
        var hasher = users.PasswordHasher;
        var account = new PlatformIdentityUser();
        var hashes = new string[passwords.Count];
        Parallel.For(0, passwords.Count, Parallelism(), index => hashes[index] = hasher.HashPassword(account, passwords[index]));
        return hashes;
    }

    public IReadOnlyList<bool> Differ(IReadOnlyList<PasswordCheck> checks)
    {
        var hasher = users.PasswordHasher;
        var account = new PlatformIdentityUser();
        var differs = new bool[checks.Count];
        Parallel.For(0, checks.Count, Parallelism(), index => differs[index] = checks[index].Hash is not { } hash
            || hasher.VerifyHashedPassword(account, hash, checks[index].Password) == PasswordVerificationResult.Failed);
        return differs;
    }

    public async Task<string> HashAsync(string password, CancellationToken cancellationToken)
    {
        await Hashing.WaitAsync(cancellationToken);
        try { return users.PasswordHasher.HashPassword(new PlatformIdentityUser(), password); }
        finally { Hashing.Release(); }
    }

    public async Task<bool> MatchesAsync(string hash, string password, CancellationToken cancellationToken)
    {
        await Hashing.WaitAsync(cancellationToken);
        try { return users.PasswordHasher.VerifyHashedPassword(new PlatformIdentityUser(), hash, password) != PasswordVerificationResult.Failed; }
        finally { Hashing.Release(); }
    }

    // a sheet hashed at once keeps one processor free too, like the hashing one by one above
    private static ParallelOptions Parallelism() => new() { MaxDegreeOfParallelism = Math.Max(1, Environment.ProcessorCount - 1) };
}
