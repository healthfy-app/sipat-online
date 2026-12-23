using Microsoft.AspNetCore.Http;
using SipatOnline.Learning.Application.Videos;
using SipatOnline.Learning.Domain.Catalog;

namespace SipatOnline.Learning.Endpoints.Videos;

/// <summary>
/// What the upload queue of the browser reads, the same for the operation and for a company: one queue sends to either.
/// </summary>
internal static class VideoUploadAnswers
{
    private static IResult InTheForm() =>
        Results.Ok(new MultipartVideoUploadResponse(DirectUploadStart.Multipart, VideoUploadRules.MaximumSizeBytes));

    public static IResult Opened(DirectUploadStart start) =>
        start.Ticket is not { } ticket
            ? InTheForm()
            : Results.Ok(new DirectVideoUploadResponse(
                DirectUploadStart.Direct,
                ticket.VideoId,
                ticket.UploadUrl.AbsoluteUri,
                HttpMethods.Put,
                new Dictionary<string, string> { ["Content-Type"] = ticket.ContentType },
                ticket.ExpiresAt,
                VideoUploadRules.MaximumSizeBytes));

    public static IResult Opened(ChunkedUploadOpening opening) =>
        opening.Ticket is not { } start
            ? InTheForm()
            : Results.Ok(new ChunkedVideoUploadResponse(
                "chunked",
                start.VideoId,
                start.UploadId,
                start.PartSizeBytes,
                start.PartCount,
                VideoUploadParts.MaximumPerCall,
                VideoUploadRules.MaximumSizeBytes));

    public static IResult Signed(IReadOnlyList<SignedUploadPart> parts) => Results.Ok(new SignedUploadPartsResponse(
        parts.Select(part => new SignedUploadPartResponse(part.PartNumber, part.UploadUrl.AbsoluteUri)).ToArray()));

    public static IResult Stored(IReadOnlyList<StoredUploadPart> parts) => Results.Ok(new StoredUploadPartsResponse(
        parts.Select(part => new StoredUploadPartResponse(part.PartNumber, part.SizeBytes)).ToArray()));

    /// <summary>The video that joined the library, at the address of its file.</summary>
    public static IResult Created(PlatformCourseVideo video) =>
        Results.Created(VideoAddresses.File(video.Id), PlatformCourseVideoResponse.From(video));
}
