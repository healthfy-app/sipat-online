using Microsoft.Extensions.Logging;
using SipatOnline.Learning.Application.Certificates.Archive;

namespace SipatOnline.Learning.Infrastructure.Certificates.Archive;

/// <summary>The lines of the certificates, each under the name it always had, so the filters of the dashboard still find them.</summary>
internal sealed class CertificateArchiveLog(ILoggerFactory loggers) : ICertificateArchiveLog
{
    private const string Folder = "SipatOnline.Learning.Infrastructure.Certificates.Archive";

    private readonly ILogger rounds = loggers.CreateLogger($"{Folder}.CertificateArchiveWorker");
    private readonly ILogger places = loggers.CreateLogger($"{Folder}.CertificateArchiver");
    private readonly ILogger documents = loggers.CreateLogger($"{Folder}.CertificateDocuments");

    public void Issued(int count) => rounds.LogInformation("{Count} certificates issued to people who concluded their training", count);

    public void NotIssued(Guid participantId, Exception failure) =>
        rounds.LogError("The certificate of the participant {ParticipantId} could not be issued: {Failure}", participantId, failure.GetType().Name);

    public void Placed(int count) => rounds.LogInformation("{Count} certificates saved or moved in the archive", count);

    public void NotPlaced(Guid certificateId, Exception failure) =>
        places.LogError(failure, "The certificate {CertificateId} could not be saved in the archive", certificateId);

    public void NotRead(Guid certificateId, Exception failure) =>
        documents.LogWarning(failure, "The certificate {CertificateId} could not be read from the archive", certificateId);
}
