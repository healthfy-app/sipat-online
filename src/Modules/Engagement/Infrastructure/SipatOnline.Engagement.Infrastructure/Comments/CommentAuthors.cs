using Microsoft.EntityFrameworkCore;
using SipatOnline.Engagement.Application.Comments;
using SipatOnline.Identity.Contracts;
using SipatOnline.Infrastructure.Persistence;
using SipatOnline.Infrastructure.Persistence.Engagement.Comments;
using SipatOnline.Infrastructure.Persistence.Identity.Profile;

namespace SipatOnline.Engagement.Infrastructure.Comments;

/// <summary>Who wrote the comments, as their accounts are now. Who wrote as the operation is not looked for: it is never named.</summary>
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
            new CommentAuthor(person.DisplayName, ProfilePictureAddress.Of(person.Id, person.Picture), person.UnitId));
    }
}
