namespace SipatOnline.Learning.Application.Playback;

/// <summary>Whether what the browser says was watched can be true.</summary>
public interface IPlaybackEvidenceVerifier
{
    /// <summary>
    /// Whether the stretch fits the playback session. Asked inside the transaction of the save it is for: what is accepted
    /// is kept, or undone, with the progress.
    /// </summary>
    Task<bool> VerifyRangeAsync(
        Guid sessionId,
        Guid participantId,
        Guid lessonId,
        long startMilliseconds,
        long endMilliseconds,
        CancellationToken cancellationToken);
}
