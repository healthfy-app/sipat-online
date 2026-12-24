
namespace SipatOnline.Learning.Domain.Catalog;

public static class CatalogVideoKinds
{
    /// <summary>
    /// An extra: a video from outside (YouTube, Vimeo) with no length of its own, only listed beside the day. It never
    /// counts; with its length it counts like ours, watched in order through the provider's player.
    /// </summary>
    public static bool IsBonus(PlatformCourseVideo video) => video.Provider != VideoProvider.Sipat && video.DurationMilliseconds <= 0;

    /// <summary>Whether any of these videos counts.</summary>
    public static bool HasHouseVideo(IReadOnlyList<PlatformCourseVideo> videos) => videos.Any(video => !IsBonus(video));
}
