using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Videos.Uploads;

namespace SipatOnline.Learning.Application.CompanyVideos.Uploads;

/// <summary>Gives up an upload the company opened: nobody sends to it again.</summary>
public sealed class AbortCompanyUpload(
    CompanyVideoSending sending, CompanyVideoUploads uploads, IUseCase<AbortChunkedUploadCommand, Done> abort)
    : IUseCase<AbortCompanyUploadCommand, Done>
{
    public async Task<Result<Done>> HandleAsync(AbortCompanyUploadCommand command, CancellationToken cancellationToken)
    {
        var company = await sending.ContinueAsync(command.VideoId, cancellationToken);
        if (!company.IsSuccess) return company.Error;
        var aborted = await abort.HandleAsync(new AbortChunkedUploadCommand(command.VideoId, command.UploadId, company.Value.Value), cancellationToken);
        if (aborted.IsSuccess) await uploads.ClosedAsync(command.VideoId, cancellationToken);
        return aborted;
    }
}
