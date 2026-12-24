namespace SipatOnline.Learning.Domain.Quality;

/// <summary>The way the file came, and why the server was needed when it was; an app opened before this was measured tells neither.</summary>
public sealed record PlaybackDelivery(string? Way, string? FallbackReason)
{
    /// <summary>The file came straight from the storage.</summary>
    public const string Storage = "storage";

    /// <summary>The file came through the API: the viewer's network did not get it from the storage.</summary>
    public const string Server = "server";

    private static readonly string[] Ways = [Storage, Server];

    /// <summary>Why the server was needed: the check before playing, an error, a file that did not start, or one that stopped.</summary>
    private static readonly string[] FallbackReasons = ["probe", "error", "timeout", "stall"];

    internal bool IsKnown =>
        (Way is null || Ways.Contains(Way, StringComparer.Ordinal))
        && (FallbackReason is null || FallbackReasons.Contains(FallbackReason, StringComparer.Ordinal));
}
