namespace SipatOnline.Learning.Application.Quality.Viewers;

/// <summary>What the sessions behind a number of the page have in common.</summary>
public enum SessionTrait
{
    Connection,
    Device,
    Quality,
    Day,
    Delivery,

    /// <summary>The viewer's own hour.</summary>
    Hour,
    Video,
}
