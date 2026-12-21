namespace SipatOnline.Engagement.Application.Comments.Likes;

/// <summary>Where the report finds the picture of a video, and a frame of it when it has none.</summary>
public static class VideoPictures
{
    private const string CatalogPrefix = "catalog:";

    /// <summary>The video of the operation's library a lesson plays (<c>catalog:{id}</c>), or null when it is not one.</summary>
    public static Guid? CatalogId(string reference) =>
        reference.StartsWith(CatalogPrefix, StringComparison.Ordinal) && Guid.TryParse(reference[CatalogPrefix.Length..], out var id) ? id : null;

    /// <summary>The picture of a YouTube video, or the one the library keeps of its own video; none without either.</summary>
    public static string? Picture(string? youTubeId, Guid? libraryVideoId, bool hasPicture, DateTimeOffset? pictureUpdatedAt) =>
        youTubeId is not null ? $"https://i.ytimg.com/vi/{youTubeId}/hqdefault.jpg"
            : libraryVideoId is { } id && hasPicture ? $"/api/platform/catalog/videos/{id:D}/thumbnail?v={pictureUpdatedAt?.ToUnixTimeMilliseconds()}"
            : null;

    /// <summary>The file of the library's own video (sent to us, not of a provider), to take a frame of.</summary>
    public static string? OwnFile(Guid? libraryVideoId, string? provider) =>
        libraryVideoId is { } id && provider == "Sipat" ? $"/api/platform/catalog/videos/{id:D}/file" : null;
}
