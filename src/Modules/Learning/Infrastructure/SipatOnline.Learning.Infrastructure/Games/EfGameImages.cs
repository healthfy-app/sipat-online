using Microsoft.EntityFrameworkCore;
using SipatOnline.Learning.Application.Games;
using SipatOnline.Learning.Domain.Games;

namespace SipatOnline.Learning.Infrastructure.Games;

public sealed class EfGameImages(PlatformDbContext db) : IGameImages
{
    public async Task AddAsync(GameImage image, CancellationToken cancellationToken)
    {
        db.GameImages.Add(new GameImageEntity { Id = image.Id, ContentType = image.ContentType, Data = image.Data, CreatedAt = image.CreatedAt });
        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task<GameImage?> FindAsync(Guid imageId, CancellationToken cancellationToken) =>
        await db.GameImages.AsNoTracking().Where(image => image.Id == imageId)
            .Select(image => new GameImage(image.Id, image.ContentType, image.Data, image.CreatedAt)).SingleOrDefaultAsync(cancellationToken);
}
