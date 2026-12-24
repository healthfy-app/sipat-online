using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Videos.Uploads;

namespace SipatOnline.Learning.Application.CompanyVideos.Uploads;

/// <summary>Opens an upload in parts for the company, kept as its own like <see cref="StartCompanyVideoUpload"/>.</summary>
public sealed class StartCompanyChunkedUpload(
    CompanyVideoSending sending, CompanyVideoUploads uploads, IUseCase<StartChunkedVideoUploadCommand, ChunkedUploadOpening> start)
    : IUseCase<StartCompanyChunkedUploadCommand, ChunkedUploadOpening>
{
    public async Task<Result<ChunkedUploadOpening>> HandleAsync(StartCompanyChunkedUploadCommand command, CancellationToken cancellationToken)
    {
        var company = await sending.EnterAsync(command.SizeBytes, cancellationToken);
        if (!company.IsSuccess) return company.Error;
        var started = await start.HandleAsync(
            new StartChunkedVideoUploadCommand(command.ContentType, command.SizeBytes, OwnerId: company.Value.Value), cancellationToken);
        if (started.IsSuccess && started.Value.Ticket is { } ticket) await uploads.OpenedAsync(ticket.VideoId, company.Value, cancellationToken);
        return started;
    }
}
