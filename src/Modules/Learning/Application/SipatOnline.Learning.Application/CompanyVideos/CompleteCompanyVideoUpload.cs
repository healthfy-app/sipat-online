using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Videos;
using SipatOnline.Learning.Domain.Catalog;

namespace SipatOnline.Learning.Application.CompanyVideos;

/// <summary>
/// The upload of the company becomes one of its videos: only for the company that opened it, and only when what arrived fits
/// in its room. It joins the company's own list; it enters a training from the days or the editor. The record of the upload
/// stays: asked again after a lost answer, it is "already concluded", not "not found".
/// </summary>
public sealed class CompleteCompanyVideoUpload(
    CompanyVideoSending sending, CompanyVideoUploads uploads, IUseCase<CompleteVideoUploadCommand, PlatformCourseVideo> complete)
    : IUseCase<CompleteCompanyVideoUploadCommand, PlatformCourseVideo>
{
    public async Task<Result<PlatformCourseVideo>> HandleAsync(CompleteCompanyVideoUploadCommand command, CancellationToken cancellationToken)
    {
        var company = await sending.EnterAsync(sizeBytes: null, cancellationToken);
        if (!company.IsSuccess) return company.Error;
        var allowed = await uploads.CheckCompletionAsync(command.VideoId, company.Value, cancellationToken);
        if (!allowed.IsSuccess) return allowed.Error;
        return await complete.HandleAsync(
            new CompleteVideoUploadCommand(command.VideoId, new NewVideoDetails(command.Title, command.DurationMilliseconds, OwnerId: company.Value.Value)), cancellationToken);
    }
}
