using SipatOnline.Learning.Application.Videos;

namespace SipatOnline.Learning.Application.Playback;

/// <summary>
/// Where the API gives one video: its file, what plays along with it, and its picture. The files are the same for everyone;
/// a participant opens them by the video of their day, and the operation by the video of its library.
/// </summary>
public sealed class VideoFileAddresses
{
    private readonly string video;
    private readonly string file;
    private readonly string audio;

    private VideoFileAddresses(string video, string file, string audio) => (this.video, this.file, this.audio) = (video, file, audio);

    public static VideoFileAddresses OfLesson(Guid lessonId) => new($"/api/learning/lessons/{lessonId:D}", "media", "audio");

    public static VideoFileAddresses OfLibrary(Guid videoId) => new(VideoAddresses.Of(videoId), "file", "dubs");

    /// <param name="quality">One of its other versions; null is the one every video has.</param>
    /// <param name="viaServer">Handed over by the API itself, for a network that does not reach the storage.</param>
    public string File(string? quality = null, bool viaServer = false) => $"{video}/{file}{Asked(quality, viaServer)}";

    public string Captions(string language) => $"{video}/captions/{Uri.EscapeDataString(language)}";

    /// <param name="viaServer">Handed over by the API itself, for a network that does not reach the storage.</param>
    public string Audio(string language, bool viaServer = false) => $"{video}/{audio}/{Uri.EscapeDataString(language)}{Asked(null, viaServer)}";

    /// <summary>The address changes with the picture, so the browser can keep it.</summary>
    public string Picture(DateTimeOffset changedAt) => $"{video}/thumbnail?v={changedAt.ToUnixTimeMilliseconds()}";

    private static string Asked(string? quality, bool viaServer) => (quality, viaServer) switch
    {
        (null, false) => string.Empty,
        (null, true) => "?via=server",
        (_, false) => $"?quality={quality}",
        (_, true) => $"?quality={quality}&via=server",
    };
}
