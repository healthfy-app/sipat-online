using Microsoft.AspNetCore.Http;
using SipatOnline.Learning.Application.Videos;

namespace SipatOnline.Learning.Endpoints.Videos;

/// <summary>What the routes that change the picture of a video answer.</summary>
internal static class VideoPictureAnswers
{
    /// <summary>Where the picture just changed is.</summary>
    public static IResult Changed(Guid videoId, DateTimeOffset at) => Results.Ok(new { thumbnailUrl = VideoAddresses.Picture(videoId, at) });
}
