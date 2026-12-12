namespace SipatOnline.Learning.Application.Catalog;

public static class CatalogVideoKinds
{
    /// <summary>An extra: a video from outside (YouTube, Vimeo) with no length of its own, only listed beside the day.</summary>
    public static bool IsBonus(PlatformCourseVideo video) => video.Provider != VideoProvider.Sipat && video.DurationMilliseconds <= 0;
}
