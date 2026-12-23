namespace SipatOnline.Learning.Contracts;

/// <summary>Where the files of the videos come from.</summary>
public interface IVideoFileHost
{
    /// <summary>Scheme and host the links to the videos point to; null when the API hands the files over itself.</summary>
    string? Origin { get; }
}
