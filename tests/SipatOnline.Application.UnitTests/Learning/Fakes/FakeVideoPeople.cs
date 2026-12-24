using SipatOnline.Learning.Application.Dubs;
using SipatOnline.Learning.Domain.Dubs;

namespace SipatOnline.Application.UnitTests.Learning.Fakes;

/// <summary>Who tells the people of a video apart: one woman, unless the test says who is there.</summary>
internal sealed class FakeVideoPeople : IVideoPeople
{
    public HeardPeople Heard { get; set; } = new([new SpeakingTurn(0, 60, 0)], new Dictionary<int, double> { [0] = 210 });

    /// <summary>What goes wrong instead.</summary>
    public Exception? Wrong { get; set; }

    /// <summary>How many times a video was listened to.</summary>
    public int Listened { get; private set; }

    public Task<HeardPeople> ListenAsync(Guid videoId, CancellationToken cancellationToken)
    {
        Listened++;
        return Wrong is null ? Task.FromResult(Heard) : throw Wrong;
    }
}
