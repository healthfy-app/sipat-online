using Microsoft.EntityFrameworkCore;
using SipatOnline.Identity.Application.Signup;
using SipatOnline.Identity.Domain.Signup;

namespace SipatOnline.Infrastructure.Signup;

/// <summary>What the signup does not keep past its time: forgotten requests, and the receipts of the ones decided.</summary>
public static class SignupRetention
{
    public static readonly TimeSpan PendingKept = TimeSpan.FromDays(60);
    public static readonly TimeSpan RefusedKept = TimeSpan.FromDays(30);

    public static async Task<int> PurgeAsync(PlatformDbContext db, DateTimeOffset now, CancellationToken token)
    {
        var forgotten = now - PendingKept;
        var refused = now - RefusedKept;
        return await db.SignupRequests.Where(item =>
            (item.Status == SignupStatus.Pending && item.CreatedAt < forgotten) ||
            (item.Status == SignupStatus.Refused && item.DecidedAt < refused)).ExecuteDeleteAsync(token);
    }
}
