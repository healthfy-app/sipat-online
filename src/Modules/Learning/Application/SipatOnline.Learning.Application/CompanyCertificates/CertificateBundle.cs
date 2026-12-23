using System.Runtime.CompilerServices;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Application.Plans;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Catalog;
using SipatOnline.Learning.Application.Certificates;
using SipatOnline.Learning.Application.Certificates.Archive;
using SipatOnline.Learning.Domain.Catalog;
using SipatOnline.Learning.Domain.Games;
using SipatOnline.Learning.Domain.Programs;

namespace SipatOnline.Learning.Application.CompanyCertificates;

/// <summary>
/// Many certificates of a company in one .zip, a folder for each unit. They are read a batch at a time (one query per batch,
/// not one per certificate) and the pictures of each template once.
/// </summary>
public sealed class CertificateBundle(ICertificateStore store, CertificateDecoration decoration, CertificateOpening opening, IZipWriter zip)
{
    /// <summary>How many certificates are read from the database at a time.</summary>
    private const int Batch = 100;

    public Task<Stream> OpenAsync(Guid companyId, IReadOnlyList<CertificateZipEntry> entries, CancellationToken token) =>
        zip.WriteAsync(FilesAsync(companyId, entries, token), token);

    private async IAsyncEnumerable<ZipItem> FilesAsync(
        Guid companyId, IReadOnlyList<CertificateZipEntry> entries, [EnumeratorCancellation] CancellationToken token)
    {
        var names = new CertificateZipNames();
        var drawn = new Dictionary<Guid, DrawnPictures>();
        foreach (var batch in entries.Chunk(Batch))
        {
            var certificates = await store.OfAsync(companyId, [.. batch.Select(entry => entry.Id)], token);
            foreach (var entry in batch)
            {
                if (!certificates.TryGetValue(entry.Id, out var certificate)) continue;
                var template = certificate.TemplateId ?? Guid.Empty;
                if (!drawn.TryGetValue(template, out var pictures))
                    drawn[template] = pictures = await decoration.OfAsync(companyId, certificate.TemplateId, token);
                yield return new ZipItem(names.Of(entry), await opening.OpenAsync(new(certificate, entry.ArchiveKey), pictures, token));
            }
        }
    }
}
