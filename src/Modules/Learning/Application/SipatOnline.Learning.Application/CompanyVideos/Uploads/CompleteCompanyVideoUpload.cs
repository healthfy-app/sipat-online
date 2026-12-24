using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Videos;
using SipatOnline.Learning.Application.Videos.Uploads;
using SipatOnline.Learning.Domain.Catalog;

namespace SipatOnline.Learning.Application.CompanyVideos.Uploads;

/// <summary>
/// The upload of the company becomes one of its videos, when what arrived fits in its room: what the browser said at the
/// start may be wrong. It joins the company's own list; it enters a training from the days or the editor. The record of the
/// upload stays: asked again after a lost answer, it is "already concluded", not "not found".
/// </summary>
public sealed class CompleteCompanyVideoUpload(CompanyVideoSending sending, IUseCase<CompleteVideoUploadCommand, PlatformCourseVideo> complete)
    : IUseCase<CompleteCompanyVideoUploadCommand, PlatformCourseVideo>
{
    public Task<Result<PlatformCourseVideo>> HandleAsync(CompleteCompanyVideoUploadCommand command, CancellationToken cancellationToken) =>
        sending.ContinueAsync(command.VideoId, cancellationToken).Then(company => complete.HandleAsync(
            new CompleteVideoUploadCommand(command.VideoId, new NewVideoDetails(command.Title, command.DurationMilliseconds, OwnerId: company.Value)),
            cancellationToken));
}
