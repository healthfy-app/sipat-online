using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Videos.Uploads;

namespace SipatOnline.Learning.Application.CompanyVideos.Uploads;

/// <summary>
/// Says how the company sends a video. The bucket knows only the id: the upload is kept as this company's, so no other one
/// concludes it.
/// </summary>
public sealed class StartCompanyVideoUpload(
    CompanyVideoSending sending, CompanyVideoUploads uploads, IUseCase<StartVideoUploadCommand, DirectUploadStart> start)
    : IUseCase<StartCompanyVideoUploadCommand, DirectUploadStart>
{
    public async Task<Result<DirectUploadStart>> HandleAsync(StartCompanyVideoUploadCommand command, CancellationToken cancellationToken)
    {
        var company = await sending.EnterAsync(command.SizeBytes, cancellationToken);
        if (!company.IsSuccess) return company.Error;
        var started = await start.HandleAsync(new StartVideoUploadCommand(command.ContentType, command.SizeBytes, company.Value.Value), cancellationToken);
        if (started.IsSuccess && started.Value.Ticket is { } ticket) await uploads.OpenedAsync(ticket.VideoId, company.Value, cancellationToken);
        return started;
    }
}
