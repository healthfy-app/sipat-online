using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using SipatOnline.Learning.Application.Videos;
using SipatOnline.Learning.Application.Videos.Uploads;
using SipatOnline.Learning.Domain.Catalog;

namespace SipatOnline.Learning.Endpoints.Videos;

/// <summary>
/// What the upload queue of the browser reads, the same for the operation and for a company: one queue sends to either.
/// </summary>
internal static class VideoUploadAnswers
{
    private static Ok<MultipartVideoUploadResponse> InTheForm() =>
        TypedResults.Ok(new MultipartVideoUploadResponse(DirectUploadStart.Multipart, VideoUploadRules.MaximumSizeBytes));

    public static Results<Ok<MultipartVideoUploadResponse>, Ok<DirectVideoUploadResponse>> Opened(DirectUploadStart start) =>
        start.Ticket is not { } ticket
            ? InTheForm()
            : TypedResults.Ok(new DirectVideoUploadResponse(
                DirectUploadStart.Direct,
                ticket.VideoId,
                ticket.UploadUrl.AbsoluteUri,
                HttpMethods.Put,
                new Dictionary<string, string> { ["Content-Type"] = ticket.ContentType },
                ticket.ExpiresAt,
                VideoUploadRules.MaximumSizeBytes));

    public static Results<Ok<MultipartVideoUploadResponse>, Ok<ChunkedVideoUploadResponse>> Opened(ChunkedUploadOpening opening) =>
        opening.Ticket is not { } start
            ? InTheForm()
            : TypedResults.Ok(new ChunkedVideoUploadResponse(
                "chunked",
                start.VideoId,
                start.UploadId,
                start.PartSizeBytes,
                start.PartCount,
                VideoUploadParts.MaximumPerCall,
                VideoUploadRules.MaximumSizeBytes));

    public static Ok<SignedUploadPartsResponse> Signed(IReadOnlyList<SignedUploadPart> parts) => TypedResults.Ok(new SignedUploadPartsResponse(
        parts.Select(part => new SignedUploadPartResponse(part.PartNumber, part.UploadUrl.AbsoluteUri)).ToArray()));

    public static Ok<StoredUploadPartsResponse> Stored(IReadOnlyList<StoredUploadPart> parts) => TypedResults.Ok(new StoredUploadPartsResponse(
        parts.Select(part => new StoredUploadPartResponse(part.PartNumber, part.SizeBytes)).ToArray()));

    /// <summary>The video that joined the library, at the address of its file.</summary>
    public static Created<PlatformCourseVideoResponse> Created(PlatformCourseVideo video) =>
        TypedResults.Created(VideoAddresses.File(video.Id), PlatformCourseVideoResponse.From(video));
}
