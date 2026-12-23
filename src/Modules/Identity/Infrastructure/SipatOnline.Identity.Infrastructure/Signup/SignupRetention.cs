using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.Identity.Application.Signup;
using SipatOnline.Identity.Domain.Signup;
using SipatOnline.Infrastructure;

namespace SipatOnline.Identity.Infrastructure.Signup;

/// <summary>What the signup does not keep past its time: forgotten requests, and the receipts of the ones refused.</summary>
public sealed class SignupRetention(PlatformDbContext db, IOptions<SignupOptions> options) : IRetention
{
    public string Subject => "signup requests";

    public Task<int> PurgeAsync(DateTimeOffset now, CancellationToken cancellationToken)
    {
        var forgotten = now - options.Value.PendingKept;
        var refused = now - options.Value.RefusedKept;
        return db.SignupRequests.Where(item =>
            (item.Status == SignupStatus.Pending && item.CreatedAt < forgotten) ||
            (item.Status == SignupStatus.Refused && item.DecidedAt < refused)).ExecuteDeleteAsync(cancellationToken);
    }
}
