using SipatOnline.Learning.Application.Activities;
using SipatOnline.Learning.Domain.Participation;

namespace SipatOnline.Application.UnitTests.Learning.Fakes;

/// <summary>The games every day went out with; none when none is said.</summary>
internal sealed class FakeDeliveredGames(DeliveredGames? games = null) : IDeliveredGames
{
    public Task<DeliveredGames?> FindAsync(DeliveredDay day, CancellationToken cancellationToken) => Task.FromResult(games);
}
