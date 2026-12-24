using Microsoft.EntityFrameworkCore;
using SipatOnline.Identity.Contracts;
using SipatOnline.Infrastructure.Persistence.Identity.Profile;
using SipatOnline.Learning.Application.Ranking;

namespace SipatOnline.Learning.Infrastructure.Ranking;

/// <summary>The pictures and the characters of the people listed, from their profiles. Nobody listed, nothing asked.</summary>
public sealed class EfRankingFaces(PlatformDbContext db) : IRankingFaces
{
    public async Task<IReadOnlyDictionary<Guid, string>> PicturesAsync(Guid companyId, IReadOnlyCollection<Guid> people, CancellationToken cancellationToken) =>
        people.Count == 0 ? new Dictionary<Guid, string>()
            : (await db.UserPictures.AsNoTracking().OfCompany(companyId).Where(item => people.Contains(item.UserId))
                .Select(item => new { item.UserId, item.Version }).ToListAsync(cancellationToken))
                .ToDictionary(item => item.UserId, item => ProfilePictureAddress.Of(item.UserId, item.Version));

    public async Task<IReadOnlyDictionary<Guid, string>> AvatarsAsync(Guid companyId, IReadOnlyCollection<Guid> people, CancellationToken cancellationToken) =>
        people.Count == 0 ? new Dictionary<Guid, string>()
            : await db.UserAvatars.AsNoTracking().OfCompany(companyId).Where(item => people.Contains(item.UserId))
                .ToDictionaryAsync(item => item.UserId, item => item.Look, cancellationToken);
}
