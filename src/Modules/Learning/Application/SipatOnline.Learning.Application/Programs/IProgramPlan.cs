namespace SipatOnline.Learning.Application.Programs;

/// <summary>What the company's plan lets its trainings use.</summary>
public interface IProgramPlan
{
    Task<bool> HasGamesAsync(CancellationToken cancellationToken);

    Task<IReadOnlySet<Guid>> HiddenSubjectsAsync(CancellationToken cancellationToken);

    Task<IReadOnlySet<Guid>> HiddenVideosAsync(CancellationToken cancellationToken);

    /// <summary>Whether this video is one of <see cref="HiddenVideosAsync"/>, without reading the others.</summary>
    Task<bool> HidesVideoAsync(Guid videoId, CancellationToken cancellationToken);
}
