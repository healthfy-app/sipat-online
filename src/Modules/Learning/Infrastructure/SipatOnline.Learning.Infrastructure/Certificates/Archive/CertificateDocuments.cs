using System.IO.Compression;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using SipatOnline.Learning.Application.Certificates;
using SipatOnline.Learning.Application.CompanyCertificates;

namespace SipatOnline.Learning.Infrastructure.Certificates.Archive;

/// <summary>The PDFs handed over: the ones saved in the archive, one by one or many in a .zip.</summary>
public sealed class CertificateDocuments(PlatformDbContext db, CertificateTemplates templates, ICertificatePdfRenderer renderer,
    ICertificateArchive archive, ILogger<CertificateDocuments> logger) : ICertificateDocuments
{
    /// <summary>How many certificates of the .zip are read from the database at a time.</summary>
    private const int ZipBatch = 100;

    private const int CopyBuffer = 81_920;

    public async Task<Stream> OpenAsync(ParticipationCertificate certificate, CancellationToken token)
    {
        var key = archive.IsAvailable && !certificate.PicturesCompleted
            ? await db.ParticipationCertificates.AsNoTracking().Where(row => row.Id == certificate.Id).Select(row => row.ArchiveKey).SingleOrDefaultAsync(token)
            : null;
        return await OpenAsync(certificate, key, token);
    }

    public async Task<Stream> ZipAsync(Guid tenantId, IReadOnlyList<CertificateZipEntry> entries, CancellationToken token)
    {
        var file = new FileStream(Path.GetTempFileName(), FileMode.Create, FileAccess.ReadWrite, FileShare.None, CopyBuffer,
            FileOptions.DeleteOnClose | FileOptions.Asynchronous);
        try
        {
            await WriteZipAsync(file, tenantId, entries, token);
            file.Position = 0;
            return file;
        }
        catch
        {
            await file.DisposeAsync();
            throw;
        }
    }

    /// <summary>
    /// The certificates are read a batch at a time (one query per batch, not one per certificate) and the pictures of each
    /// template once.
    /// </summary>
    private async Task WriteZipAsync(Stream target, Guid tenantId, IReadOnlyList<CertificateZipEntry> entries, CancellationToken token)
    {
        using var zip = new ZipArchive(target, ZipArchiveMode.Create, leaveOpen: true);
        var names = new CertificateZipNames();
        var drawn = new Dictionary<Guid, DrawnPictures>();
        foreach (var batch in entries.Chunk(ZipBatch))
        {
            var ids = batch.Select(entry => entry.Id).ToArray();
            var snapshots = await db.ParticipationCertificates.AsNoTracking().OfCompany(tenantId).Where(row => ids.Contains(row.Id))
                .Select(row => new { row.Id, row.SnapshotJson }).ToDictionaryAsync(row => row.Id, row => row.SnapshotJson, token);
            foreach (var entry in batch)
            {
                if (!snapshots.TryGetValue(entry.Id, out var json)) continue;
                var certificate = CertificateSnapshots.Read(json);
                var template = certificate.TemplateId ?? Guid.Empty;
                if (!drawn.TryGetValue(template, out var chosen))
                    drawn[template] = chosen = await templates.OfAsync(tenantId, certificate.TemplateId, token);
                await using var document = await OpenAsync(chosen.On(certificate), entry.ArchiveKey, token);
                await using var output = zip.CreateEntry(names.Of(entry), CompressionLevel.Fastest).Open();
                await document.CopyToAsync(output, token);
            }
        }
    }

    /// <summary>The PDF of a certificate whose place in the archive (<paramref name="key"/>) was already read.</summary>
    private async Task<Stream> OpenAsync(ParticipationCertificate certificate, string? key, CancellationToken token)
    {
        // one that got pictures after it was issued is drawn with them; the PDF kept in the archive stays as it was issued
        if (archive.IsAvailable && !certificate.PicturesCompleted && key is not null)
        {
            try
            {
                if (await archive.OpenReadAsync(key, token) is { } saved) return saved;
            }
            catch (Exception exception) when (!token.IsCancellationRequested)
            {
                // the archive out of reach must not keep the person from their certificate
                logger.LogWarning(exception, "The certificate {CertificateId} could not be read from the archive", certificate.Id);
            }
        }

        return new MemoryStream(renderer.Render(certificate), writable: false);
    }
}
