using Microsoft.EntityFrameworkCore;
using SipatOnline.Engagement.Contracts;
using SipatOnline.Engagement.Domain.Help;
using SipatOnline.Infrastructure.Persistence;

namespace SipatOnline.Engagement.Infrastructure.People;

public sealed class EfPersonWritings(PlatformDbContext db) : IPersonWritings
{
    public async Task<PersonWritings> OfAsync(Guid personId, CancellationToken cancellationToken)
    {
        var acceptedAt = await db.ChatAcceptances.AsNoTracking().Where(item => item.UserId == personId).Select(item => (DateTimeOffset?)item.AcceptedAt)
            .SingleOrDefaultAsync(cancellationToken);
        var mutedAt = await db.ChatMutes.AsNoTracking().Where(item => item.UserId == personId).Select(item => (DateTimeOffset?)item.MutedAt)
            .SingleOrDefaultAsync(cancellationToken);
        var messages = await db.ChatMessages.AsNoTracking().Where(item => item.AuthorId == personId).OrderBy(item => item.Id)
            .Select(item => new SaidInChat(item.SentAt, item.Body, item.RemovedAt != null)).ToListAsync(cancellationToken);
        var comments = await db.VideoComments.AsNoTracking().Where(item => item.AuthorId == personId).OrderBy(item => item.Id)
            .Select(item => new SaidOnVideo(item.SentAt, item.VideoTitle, item.Body, item.RemovedAt != null)).ToListAsync(cancellationToken);
        var likes = db.VideoLikes.AsNoTracking().Where(item => item.UserId == personId);
        var liked = await likes.CountAsync(cancellationToken);
        var notes = await likes.Where(item => item.Comment != null).OrderBy(item => item.CommentedAt)
            .Select(item => new SaidOnLike(item.CommentedAt, item.Comment)).ToListAsync(cancellationToken);
        var help = (await (from message in db.HelpMessages.AsNoTracking()
                           join request in db.HelpRequests.AsNoTracking() on message.RequestId equals request.Id
                           where message.AuthorId == personId
                           orderby message.Id
                           select new { message.SentAt, request.Subject, message.Body }).ToListAsync(cancellationToken))
            .Select(item => new SaidInHelp(item.SentAt, HelpSubjectNames.Of(item.Subject), item.Body)).ToArray();
        return new PersonWritings(acceptedAt, mutedAt, messages, comments, liked, notes, help);
    }
}
