using Microsoft.EntityFrameworkCore;
using SipatOnline.Engagement.Domain.Text;
using SipatOnline.Infrastructure.Persistence;
using SipatOnline.Infrastructure.Persistence.Engagement.Comments;
using SipatOnline.Infrastructure.Persistence.Identity.Profile;

namespace SipatOnline.Engagement.Infrastructure.Comments;

/// <summary>Who wrote the comments, as everyone reads it: the operation is never named.</summary>
public sealed class CommentAuthors(PlatformDbContext db)
{
    /// <summary>The names, pictures and units of who wrote these comments.</summary>
    public async Task<IReadOnlyDictionary<Guid, CommentAuthor>> OfAsync(IEnumerable<VideoCommentEntity> comments, CancellationToken cancellationToken)
    {
        var ids = comments.Where(item => !item.FromOperation).Select(item => item.AuthorId).Distinct().ToArray();
        if (ids.Length == 0) return new Dictionary<Guid, CommentAuthor>();
        var people = await db.Users.AsNoTracking().Where(user => ids.Contains(user.Id)).Select(user => new
        {
            user.Id,
            user.DisplayName,
            user.UnitId,
            Picture = db.UserPictures.Where(picture => picture.UserId == user.Id).Select(picture => picture.Version).FirstOrDefault()
        }).ToListAsync(cancellationToken);
        return people.ToDictionary(person => person.Id, person =>
            new CommentAuthor(person.DisplayName, person.Picture is null ? null : UserPictureEntity.Link(person.Id, person.Picture), person.UnitId));
    }

    public static CommentAuthor Of(VideoCommentEntity comment, IReadOnlyDictionary<Guid, CommentAuthor> authors) =>
        comment.FromOperation ? new CommentAuthor(SpeakerNames.Operation, null, null)
            : authors.GetValueOrDefault(comment.AuthorId) ?? new CommentAuthor(SpeakerNames.Unknown, null, null);
}
