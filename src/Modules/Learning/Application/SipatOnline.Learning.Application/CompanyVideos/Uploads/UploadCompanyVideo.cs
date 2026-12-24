using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Videos;
using SipatOnline.Learning.Application.Videos.Uploads;
using SipatOnline.Learning.Domain.Catalog;

namespace SipatOnline.Learning.Application.CompanyVideos.Uploads;

/// <summary>A video of the company sent through the API in one form.</summary>
public sealed class UploadCompanyVideo(CompanyVideoSending sending, IUseCase<UploadVideoCommand, PlatformCourseVideo> upload)
    : IUseCase<UploadCompanyVideoCommand, PlatformCourseVideo>
{
    public Task<Result<PlatformCourseVideo>> HandleAsync(UploadCompanyVideoCommand command, CancellationToken cancellationToken) =>
        sending.EnterAsync(command.File.SizeBytes, cancellationToken).Then(company => upload.HandleAsync(
            new UploadVideoCommand(command.File, new NewVideoDetails(command.Title, command.DurationMilliseconds, OwnerId: company.Value)), cancellationToken));
}
