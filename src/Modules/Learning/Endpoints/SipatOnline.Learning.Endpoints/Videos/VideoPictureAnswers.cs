using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using SipatOnline.Learning.Application.Videos;

namespace SipatOnline.Learning.Endpoints.Videos;

/// <summary>What the routes that change the picture of a video answer.</summary>
internal static class VideoPictureAnswers
{
    /// <summary>Where the picture just changed is.</summary>
    public static Ok<VideoPictureResponse> Changed(Guid videoId, DateTimeOffset at) => TypedResults.Ok(new VideoPictureResponse(VideoAddresses.Picture(videoId, at)));
}
