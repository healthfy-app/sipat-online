using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Application.Plans;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Catalog;
using SipatOnline.Learning.Domain.Catalog;
using SipatOnline.Learning.Domain.Games;
using SipatOnline.Learning.Domain.Programs;

namespace SipatOnline.Learning.Application.Certificates.Archive;

/// <summary>
/// Keeps the archive in step with the certificates: it saves the PDF of each certificate not saved yet (the new ones, and
/// those issued before the archive existed) and moves to its new place the PDF of someone whose company, unit, sector or
/// name changed. Each certificate is drawn once; afterwards it is only moved.
/// </summary>
public sealed class CertificateArchiver(ICertificatePlaces places, ICertificateStore store, CertificateDecoration decoration,
    ICertificatePdfRenderer renderer, ICertificateArchive archive, ICertificateArchiveLog log)
{
    /// <summary>How many certificates of the full check are read at a time.</summary>
    private const int SweepPage = 500;

    /// <summary>
    /// How many PDFs it saved or moved. Each round saves the certificates not saved yet; <paramref name="everyCertificate"/>
    /// also checks, a page at a time, the place of every certificate saved before, for the people whose company, unit,
    /// sector or name changed.
    /// </summary>
    public async Task<int> ArchiveAsync(bool everyCertificate, CancellationToken token)
    {
        if (!archive.IsAvailable) return 0;
        var done = await ArchiveAsync(await places.NotSavedAsync(token), token);
        if (!everyCertificate) return done;
        for (var skip = 0; ; skip += SweepPage)
        {
            var page = await places.SavedAsync(skip, SweepPage, token);
            done += await ArchiveAsync(page, token);
            if (page.Count < SweepPage) return done;
        }
    }

    private async Task<int> ArchiveAsync(IReadOnlyList<CertificatePlace> certificates, CancellationToken token)
    {
        var done = 0;
        foreach (var item in certificates)
        {
            var key = item.Current;
            if (item.ArchiveKey == key) continue;
            try
            {
                if (!await PlaceAsync(item, key, token)) continue;
                await places.SetAsync(item.Id, key, token);
                done++;
            }
            catch (Exception exception) when (!token.IsCancellationRequested)
            {
                // one certificate that fails does not hold the others back; it is tried again at the next round
                log.NotPlaced(item.Id, exception);
            }
        }

        return done;
    }

    /// <summary>Moved when it was saved before; drawn again only if nothing is at the old place. False: it does not exist any more.</summary>
    private async Task<bool> PlaceAsync(CertificatePlace item, string key, CancellationToken token)
    {
        if (item.ArchiveKey is { } saved && await archive.MoveAsync(saved, key, token)) return true;
        if (await store.FindAsync(item.TenantId, Guid.Empty, item.Id, PeopleScope.Everyone, token) is not { } kept) return false;
        var pictures = await decoration.OfAsync(item.TenantId, kept.Certificate.TemplateId, token);
        await archive.SaveAsync(key, renderer.Render(pictures.On(kept.Certificate)), token);
        return true;
    }
}
