using Microsoft.EntityFrameworkCore;
using SipatOnline.Learning.Application.Activities;
using SipatOnline.Learning.Domain.Distribution;
using SipatOnline.Learning.Domain.Participation;
using SipatOnline.Learning.Infrastructure.Distribution;

namespace SipatOnline.Learning.Infrastructure.Activities;

/// <summary>The games are read from what the day delivered (its snapshot); only which of them count is read from the library.</summary>
public sealed class EfDeliveredGames(PlatformDbContext db) : IDeliveredGames
{
    public async Task<DeliveredGames?> FindAsync(DeliveredDay day, CancellationToken cancellationToken)
    {
        var kept = await db.LearningContentSnapshots.AsNoTracking().OfCompany(day.TenantId.Value)
            .Where(item => item.RevisionId == day.RevisionId).Select(item => item.ContentJson).SingleOrDefaultAsync(cancellationToken);
        return FrozenContent.Read(kept) is { GamificationEnabled: true } content
            ? new DeliveredGames(content, await CountingAsync(content, cancellationToken))
            : null;
    }

    private async Task<IReadOnlySet<Guid>> CountingAsync(LearningContentSnapshot content, CancellationToken token)
    {
        var gameIds = content.Modules.Select(item => item.Id).ToArray();
        return (await db.GameModules.AsNoTracking().Where(game => game.CountsForRanking && gameIds.Contains(game.Id))
            .Select(game => game.Id).ToListAsync(token)).ToHashSet();
    }
}
