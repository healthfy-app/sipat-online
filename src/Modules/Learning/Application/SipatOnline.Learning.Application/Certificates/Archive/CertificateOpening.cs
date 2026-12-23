using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Application.Plans;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Catalog;
using SipatOnline.Learning.Domain.Catalog;
using SipatOnline.Learning.Domain.Games;
using SipatOnline.Learning.Domain.Programs;

namespace SipatOnline.Learning.Application.Certificates.Archive;

/// <summary>
/// The PDF of a certificate: the one saved in the archive, or drawn now when it is not saved yet. One that got pictures after
/// it was issued is drawn with them; the PDF kept in the archive stays as it was saved.
/// </summary>
public sealed class CertificateOpening(
    CertificateDecoration decoration, ICertificateArchive archive, ICertificatePdfRenderer renderer, ICertificateArchiveLog log)
{
    public async Task<Stream> OpenAsync(KeptCertificate kept, CancellationToken token) =>
        await OpenAsync(kept, await decoration.OfAsync(kept.Certificate.TenantId, kept.Certificate.TemplateId, token), token);

    public async Task<Stream> OpenAsync(KeptCertificate kept, DrawnPictures pictures, CancellationToken token)
    {
        if (archive.IsAvailable && !pictures.CompletedLater && kept.ArchiveKey is { } key &&
            await SavedAsync(kept.Certificate.Id, key, token) is { } saved)
        {
            return saved;
        }

        return new MemoryStream(renderer.Render(pictures.On(kept.Certificate)), writable: false);
    }

    private async Task<Stream?> SavedAsync(Guid certificateId, string key, CancellationToken token)
    {
        try
        {
            return await archive.OpenReadAsync(key, token);
        }
        catch (Exception exception) when (!token.IsCancellationRequested)
        {
            // the archive out of reach must not keep the person from their certificate
            log.NotRead(certificateId, exception);
            return null;
        }
    }
}
