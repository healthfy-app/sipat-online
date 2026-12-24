using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Videos.Uploads;

namespace SipatOnline.Learning.Application.CompanyVideos.Uploads;

/// <summary>Joins the parts of an upload the company opened; <see cref="CompleteCompanyVideoUpload"/> then makes it a video.</summary>
public sealed class FinishCompanyUpload(CompanyVideoSending sending, IUseCase<FinishChunkedUploadCommand, Done> finish)
    : IUseCase<FinishCompanyUploadCommand, Done>
{
    public Task<Result<Done>> HandleAsync(FinishCompanyUploadCommand command, CancellationToken cancellationToken) =>
        sending.ContinueAsync(command.VideoId, cancellationToken).Then(company => finish.HandleAsync(
            new FinishChunkedUploadCommand(command.VideoId, command.UploadId, company.Value), cancellationToken));
}
