namespace SipatOnline.Learning.Application.Playback;

/// <summary>Where the API gives what a video of a day plays.</summary>
public static class LessonAddresses
{
    /// <param name="quality">One of its other versions; null is the one every video has.</param>
    /// <param name="viaServer">Handed over by the API itself, for a network that does not reach the storage.</param>
    public static string Media(Guid lessonId, string? quality = null, bool viaServer = false)
    {
        var address = $"/api/learning/lessons/{lessonId:D}/media";
        return (quality, viaServer) switch
        {
            (null, false) => address,
            (null, true) => $"{address}?via=server",
            (_, false) => $"{address}?quality={quality}",
            (_, true) => $"{address}?quality={quality}&via=server",
        };
    }

    public static string Captions(Guid lessonId, string language) =>
        $"/api/learning/lessons/{lessonId:D}/captions/{Uri.EscapeDataString(language)}";

    public static string Audio(Guid lessonId, string language) =>
        $"/api/learning/lessons/{lessonId:D}/audio/{Uri.EscapeDataString(language)}";
}
