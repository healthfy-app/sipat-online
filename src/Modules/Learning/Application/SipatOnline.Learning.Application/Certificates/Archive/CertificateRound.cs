using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Application.Plans;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Catalog;
using SipatOnline.Learning.Domain.Catalog;
using SipatOnline.Learning.Domain.Games;
using SipatOnline.Learning.Domain.Programs;

namespace SipatOnline.Learning.Application.Certificates.Archive;

/// <summary>
/// A round of the certificates: first the ones of whoever concluded since the last round, so they go to the archive in this
/// one; then their PDFs, and the ones of whoever changed place.
/// </summary>
public sealed class CertificateRound(
    CertificateAutoIssuer issuer, CertificateArchiver archiver, ICertificateArchive archive, CertificateSweep sweep, ICertificateArchiveLog log)
{
    public async Task RunAsync(CancellationToken token)
    {
        var issued = await issuer.IssuePendingAsync(token);
        if (issued > 0) log.Issued(issued);
        if (!archive.IsAvailable) return;

        var everyCertificate = sweep.IsDue;
        var placed = await archiver.ArchiveAsync(everyCertificate, token);
        if (everyCertificate) sweep.Done();
        if (placed > 0) log.Placed(placed);
    }
}
