using SipatOnline.Learning.Domain.Catalog;

namespace SipatOnline.Learning.Application.Dubs;

/// <summary>A dub being made, sentence by sentence.</summary>
public interface IDubRecording
{
    /// <summary>
    /// Speaks one more sentence; how many seconds it takes. A sentence that voice already said for this video, in a dub left
    /// halfway or in the one before, is not spoken (nor paid for) again.
    /// </summary>
    Task<double> SpeakAsync(string text, string language, string speaker, CancellationToken cancellationToken);

    /// <summary>
    /// Lays what was spoken over the original sound, each sentence in its <paramref name="places"/>, and keeps it as
    /// <paramref name="rendition"/> of the video.
    /// </summary>
    Task KeepAsync(IReadOnlyList<DubPlace> places, VideoRendition rendition, CancellationToken cancellationToken);
}
