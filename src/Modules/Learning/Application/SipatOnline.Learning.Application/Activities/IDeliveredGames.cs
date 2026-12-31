using SipatOnline.Learning.Domain.Participation;

namespace SipatOnline.Learning.Application.Activities;

/// <summary>The games the days went out with. They are of the day, not of who plays them.</summary>
public interface IDeliveredGames
{
    /// <summary>Null when the day went out without games, or with nothing that can be read.</summary>
    Task<DeliveredGames?> FindAsync(DeliveredDay day, CancellationToken cancellationToken);
}
