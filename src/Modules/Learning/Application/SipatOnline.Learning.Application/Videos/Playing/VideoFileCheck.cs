using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Videos.Uploads;
using SipatOnline.Learning.Domain.Catalog;

namespace SipatOnline.Learning.Application.Videos.Playing;

/// <summary>The rules of a video file (<see cref="VideoUploadRules"/>) said as a refusal.</summary>
public static class VideoFileCheck
{
    /// <summary>What the browser says of a file before sending it; null when it may.</summary>
    public static DomainError? Refuse(string? contentType, long sizeBytes) =>
        !VideoUploadRules.IsVideoContentType(contentType) ? VideoErrors.TypeInvalid
            : !VideoUploadRules.IsSizeValid(sizeBytes) ? VideoErrors.SizeInvalid
            : null;

    /// <summary>What really arrived; null when it is a video inside the limits.</summary>
    public static DomainError? Refuse(UploadedObject uploaded) =>
        !VideoUploadRules.IsSizeValid(uploaded.SizeBytes) ? VideoErrors.SizeInvalid
            : !VideoUploadRules.HasSignature(uploaded.Header, uploaded.ContentType) ? VideoErrors.ContentInvalid
            : null;
}
