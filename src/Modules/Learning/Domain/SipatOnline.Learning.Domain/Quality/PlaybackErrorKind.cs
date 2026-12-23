namespace SipatOnline.Learning.Domain.Quality;

/// <summary>What stopped a video from playing.</summary>
public enum PlaybackErrorKind
{
    Network,
    Decode,
    Source,
    Unknown,
}
