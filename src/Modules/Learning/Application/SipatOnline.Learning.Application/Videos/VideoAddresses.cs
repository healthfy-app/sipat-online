namespace SipatOnline.Learning.Application.Videos;

/// <summary>Where a video of the library is: itself, its file and its picture.</summary>
public static class VideoAddresses
{
    public static string Of(Guid videoId) => $"/api/platform/catalog/videos/{videoId:D}";

    public static string File(Guid videoId) => $"{Of(videoId)}/file";

    /// <summary>The address changes with the picture, so the browser can keep it.</summary>
    public static string Picture(Guid videoId, DateTimeOffset changedAt) => $"{Of(videoId)}/thumbnail?v={changedAt.ToUnixTimeMilliseconds()}";

    /// <summary>The picture YouTube keeps of its own videos.</summary>
    public static string YouTubePicture(string externalId) => $"https://i.ytimg.com/vi/{externalId}/hqdefault.jpg";
}
