using SipatOnline.Learning.Application.Programs;

namespace SipatOnline.Application.UnitTests.Learning.Fakes;

/// <summary>What the plan of the one company of the test leaves out.</summary>
internal sealed class FakeProgramPlan(params Guid[] hiddenVideos) : IProgramPlan
{
    private static readonly IReadOnlySet<Guid> None = new HashSet<Guid>();

    public bool HasGames { get; init; } = true;

    public Task<bool> HasGamesAsync(CancellationToken cancellationToken) => Task.FromResult(HasGames);

    public Task<IReadOnlySet<Guid>> HiddenSubjectsAsync(CancellationToken cancellationToken) => Task.FromResult(None);

    public Task<IReadOnlySet<Guid>> HiddenVideosAsync(CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlySet<Guid>>(hiddenVideos.ToHashSet());

    public Task<bool> HidesVideoAsync(Guid videoId, CancellationToken cancellationToken) => Task.FromResult(hiddenVideos.Contains(videoId));
}
