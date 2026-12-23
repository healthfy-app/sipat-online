using SipatOnline.Learning.Domain.Progress;

namespace SipatOnline.Learning.Application.Playback;

/// <summary>The playback sessions open, each with what was accepted of it.</summary>
public interface IPlaybackGrants
{
    /// <summary>Keeps a session just opened.</summary>
    Task AddAsync(PlaybackGrant grant, CancellationToken cancellationToken);

    /// <summary>
    /// The session, held until the end of the caller's transaction: two stretches of the same one (the 25% mark and the save
    /// on leaving) take turns, and the second adds to what the first accepted instead of writing over it.
    /// </summary>
    Task<PlaybackGrant?> HoldAsync(Guid sessionId, CancellationToken cancellationToken);

    /// <summary>The stretches accepted by a session just held: they go in the caller's commit, with the progress.</summary>
    void Save(PlaybackGrant grant);
}
