
namespace SipatOnline.Learning.Domain.Catalog;

public static class LessonReference
{
    private const string CatalogPrefix = "catalog:";
    private const string YouTubePrefix = "youtube:";
    private const string VimeoPrefix = "vimeo:";

    public static string For(Guid id, VideoProvider provider, string? externalId) => provider switch
    {
        VideoProvider.YouTube => YouTubePrefix + externalId,
        VideoProvider.Vimeo => VimeoPrefix + externalId,
        _ => $"{CatalogPrefix}{id:D}",
    };

    public static string For(PlatformCourseVideo video) => For(video.Id, video.Provider, video.ExternalId);

    /// <summary>Whether a lesson plays a video from outside (YouTube, Vimeo). Whether it counts is another question: see <see cref="CatalogVideoKinds.IsBonus"/>.</summary>
    public static bool IsExternal(string reference) =>
        TryParseExternal(reference, out _, out _);

    /// <summary>Whether a lesson plays one of our own videos, of the library.</summary>
    public static bool IsLibrary(string reference) => reference.StartsWith(CatalogPrefix, StringComparison.Ordinal);

    /// <summary>The video of the library a lesson plays; null when it plays another kind.</summary>
    public static Guid? LibraryVideo(string reference) =>
        IsLibrary(reference) && Guid.TryParse(reference[CatalogPrefix.Length..], out var id) ? id : null;

    public static bool TryParseExternal(string reference, out VideoProvider provider, out string externalId)
    {
        provider = VideoProvider.Sipat;
        externalId = string.Empty;

        if (reference.StartsWith(YouTubePrefix, StringComparison.Ordinal))
        {
            provider = VideoProvider.YouTube;
            externalId = reference[YouTubePrefix.Length..];
        }
        else if (reference.StartsWith(VimeoPrefix, StringComparison.Ordinal))
        {
            provider = VideoProvider.Vimeo;
            externalId = reference[VimeoPrefix.Length..];
        }

        if (externalId.Length == 0)
        {
            provider = VideoProvider.Sipat;
            return false;
        }

        return true;
    }
}
