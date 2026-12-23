using SipatOnline.Learning.Domain.Games;

namespace SipatOnline.Learning.Application.Games;

/// <summary>The pictures sent for the games of the library.</summary>
public interface IGameImages
{
    Task AddAsync(GameImage image, CancellationToken cancellationToken);

    Task<GameImage?> FindAsync(Guid imageId, CancellationToken cancellationToken);
}
