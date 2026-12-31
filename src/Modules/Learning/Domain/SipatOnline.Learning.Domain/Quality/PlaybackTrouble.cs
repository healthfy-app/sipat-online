namespace SipatOnline.Learning.Domain.Quality;

/// <summary>What went wrong with a video for somebody.</summary>
public enum PlaybackTrouble
{
    /// <summary>It played and stopped to load.</summary>
    Stalled,

    /// <summary>It was asked for and never began.</summary>
    NeverStarted,
}
