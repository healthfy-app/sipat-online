using Microsoft.EntityFrameworkCore;
using SipatOnline.Engagement.Application.Comments;
using SipatOnline.Engagement.Domain.Text;
using SipatOnline.Infrastructure.Persistence;
using SipatOnline.Infrastructure.Persistence.Engagement.Comments;
using SipatOnline.Infrastructure.Persistence.Identity;

namespace SipatOnline.Engagement.Infrastructure.Comments;

/// <summary>Reads what goes beside the comments of a page of the desk: each thing once, for all of them.</summary>
public sealed class CommentDeskFactsReading(PlatformDbContext db, CommentAuthors authors)
{
    public async Task<CommentDeskFacts> OfAsync(CommentViewer viewer, CommentDeskPage page, CancellationToken cancellationToken)
    {
        var listed = page.Comments.Concat(page.Replies).ToArray();
        var names = await authors.OfAsync(listed.Concat(page.Parents), cancellationToken);
        var authorIds = listed.Select(item => item.AuthorId).Distinct().ToArray();
        return new CommentDeskFacts(names,
            await CompanyLevels.ModeratedAsync(db, viewer.Tenant, viewer.Reach, authorIds, cancellationToken),
            await MutedAsync(authorIds, cancellationToken),
            await UnitsAsync(names.Values, cancellationToken),
            await ReportsAsync(listed, cancellationToken),
            await RemoversAsync(listed, cancellationToken));
    }

    private async Task<IReadOnlySet<Guid>> MutedAsync(Guid[] authorIds, CancellationToken cancellationToken) =>
        (await db.ChatMutes.AsNoTracking().Where(item => authorIds.Contains(item.UserId)).Select(item => item.UserId).ToListAsync(cancellationToken)).ToHashSet();

    /// <summary>Of the units, only the ones of who is on this page.</summary>
    private async Task<IReadOnlyDictionary<Guid, string>> UnitsAsync(IEnumerable<CommentAuthor> people, CancellationToken cancellationToken)
    {
        var unitIds = people.Select(author => author.UnitId).OfType<Guid>().Distinct().ToArray();
        return unitIds.Length == 0 ? new Dictionary<Guid, string>()
            : await db.CompanyUnits.Where(unit => unitIds.Contains(unit.Id)).NamesAsync(cancellationToken);
    }

    private async Task<ILookup<long, string>> ReportsAsync(VideoCommentEntity[] listed, CancellationToken cancellationToken)
    {
        var listedIds = listed.Select(item => item.Id).ToArray();
        return (await db.VideoCommentReports.AsNoTracking().Where(item => listedIds.Contains(item.CommentId) && item.ResolvedAt == null)
            .Select(item => new { item.CommentId, item.Category }).ToListAsync(cancellationToken)).ToLookup(item => item.CommentId, item => item.Category);
    }

    private async Task<IReadOnlyDictionary<Guid, string>> RemoversAsync(VideoCommentEntity[] listed, CancellationToken cancellationToken)
    {
        var removerIds = listed.Where(item => item.RemovedBy != null).Select(item => item.RemovedBy!.Value).Distinct().ToArray();
        return removerIds.Length == 0 ? new Dictionary<Guid, string>()
            : await db.Users.AsNoTracking().Where(user => removerIds.Contains(user.Id)).Select(user => new { user.Id, user.DisplayName, user.TenantId })
                .ToDictionaryAsync(user => user.Id, user => SpeakerNames.Of(user.DisplayName, operation: user.TenantId is null), cancellationToken);
    }
}
