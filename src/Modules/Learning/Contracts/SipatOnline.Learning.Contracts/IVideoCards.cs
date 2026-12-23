namespace SipatOnline.Learning.Contracts;

/// <summary>The videos as those outside the trainings show them: how each looks, and how many people watched it.</summary>
public interface IVideoCards
{
    /// <summary>
    /// How each of these videos looks, by the reference its lessons keep. The name a company gave a video is that
    /// company's: only the lessons of these companies name it (null: the ones of every company).
    /// </summary>
    Task<IReadOnlyDictionary<string, VideoCard>> OfAsync(
        IReadOnlyCollection<string> references, IReadOnlyCollection<Guid>? companyIds, CancellationToken cancellationToken);

    /// <summary>How many people of these companies (null: of every one) watched each video, all the time, by its reference.</summary>
    Task<IReadOnlyDictionary<string, int>> WatchersAsync(IReadOnlyCollection<Guid>? companyIds, CancellationToken cancellationToken);
}
