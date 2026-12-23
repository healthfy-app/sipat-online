using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Application.Plans;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Infrastructure;
using SipatOnline.Infrastructure.Learning;
using SipatOnline.Infrastructure.Tenancy;
using SipatOnline.Learning.Application.Catalog;
using SipatOnline.Learning.Application.Certificates.Archive;
using SipatOnline.Learning.Domain.Catalog;
using SipatOnline.Learning.Domain.Games;
using SipatOnline.Learning.Domain.Programs;

namespace SipatOnline.Learning.Infrastructure.Certificates.Archive;

/// <summary>The lines of the certificates, each under the name it always had, so the filters of the dashboard still find them.</summary>
internal sealed class CertificateArchiveLog(ILoggerFactory loggers) : ICertificateArchiveLog
{
    private const string Folder = "SipatOnline.Learning.Infrastructure.Certificates.Archive";

    private readonly ILogger rounds = loggers.CreateLogger($"{Folder}.CertificateArchiveWorker");
    private readonly ILogger places = loggers.CreateLogger($"{Folder}.CertificateArchiver");
    private readonly ILogger documents = loggers.CreateLogger($"{Folder}.CertificateDocuments");

    public void Issued(int count) => rounds.LogInformation("{Count} certificates issued to people who concluded their training", count);

    public void Placed(int count) => rounds.LogInformation("{Count} certificates saved or moved in the archive", count);

    public void NotPlaced(Guid certificateId, Exception failure) =>
        places.LogError(failure, "The certificate {CertificateId} could not be saved in the archive", certificateId);

    public void NotRead(Guid certificateId, Exception failure) =>
        documents.LogWarning(failure, "The certificate {CertificateId} could not be read from the archive", certificateId);
}
