using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Application.Sessions;

namespace SipatOnline.Application.UnitTests.Signup;

/// <summary>What was counted of each address in each minute, in memory.</summary>
internal sealed class SignupAttempts : ILoginAttemptCounter
{
    private readonly Dictionary<MinuteWindow, int> counts = [];

    public int this[MinuteWindow window]
    {
        get => counts.GetValueOrDefault(window);
        set => counts[window] = value;
    }

    public Task<int> IncrementAsync(string key, DateTimeOffset windowStart, CancellationToken cancellationToken) =>
        Task.FromResult(++this[new MinuteWindow(key, windowStart)]);

    public Task<int> CountAsync(string key, DateTimeOffset windowStart, CancellationToken cancellationToken) =>
        Task.FromResult(this[new MinuteWindow(key, windowStart)]);

    public Task<int> PurgeBeforeAsync(DateTimeOffset cutoff, CancellationToken cancellationToken) => Task.FromResult(0);
}
