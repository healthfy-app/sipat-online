using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.Learning.Application.Certificates;

namespace SipatOnline.Learning.Infrastructure.Certificates.Archive;

/// <summary>
/// Keeps the archive in step with the certificates: it saves the PDF of each certificate not saved yet (the new ones, and
/// those issued before the archive existed) and moves to its new place the PDF of someone whose company, unit, sector or
/// name changed. Each certificate is drawn once, with the template it was issued with; afterwards it is only moved.
/// </summary>
public sealed class CertificateArchiver(PlatformDbContext db, ICertificateStore store, ICertificatePdfRenderer renderer,
    ICertificateArchive archive, ILogger<CertificateArchiver> logger)
{
    /// <summary>How many certificates of the full check are read at a time.</summary>
    private const int SweepPage = 500;

    /// <summary>
    /// How many PDFs it saved or moved. Each round saves the certificates not saved yet (a partial index keeps the search
    /// to them); <paramref name="everyCertificate"/> also checks, a page at a time, the place of every certificate saved
    /// before, for the people whose company, unit, sector or name changed.
    /// </summary>
    public async Task<int> ArchiveAsync(bool everyCertificate, CancellationToken token)
    {
        if (!archive.IsAvailable) return 0;
        var done = await ArchiveAsync(await Places(db.ParticipationCertificates.AsNoTracking()
            .Where(certificate => certificate.ArchiveKey == null)).ToListAsync(token), token);
        if (!everyCertificate) return done;
        for (var skip = 0; ; skip += SweepPage)
        {
            var page = await Places(db.ParticipationCertificates.AsNoTracking().Where(certificate => certificate.ArchiveKey != null)
                .OrderBy(certificate => certificate.Id).Skip(skip).Take(SweepPage)).ToListAsync(token);
            done += await ArchiveAsync(page, token);
            if (page.Count < SweepPage) return done;
        }
    }

    /// <summary>Only small columns: the place each certificate should be in is worked out here and compared.</summary>
    private IQueryable<CertificatePlace> Places(IQueryable<ParticipationCertificateEntity> certificates) =>
        from certificate in certificates
        join user in db.Users.AsNoTracking() on certificate.ParticipantId equals user.Id
        join company in db.Tenants.AsNoTracking() on certificate.TenantId equals company.Id
        join unit in db.CompanyUnits.AsNoTracking() on user.UnitId equals (Guid?)unit.Id into units
        from unit in units.DefaultIfEmpty()
        join sector in db.CompanySectors.AsNoTracking() on user.SectorId equals (Guid?)sector.Id into sectors
        from sector in sectors.DefaultIfEmpty()
        select new CertificatePlace
        {
            Id = certificate.Id,
            TenantId = certificate.TenantId,
            ArchiveKey = certificate.ArchiveKey,
            IssuedAt = certificate.IssuedAt,
            EventTitle = certificate.EventTitle,
            CompanyKey = company.Key,
            DisplayName = user.DisplayName,
            EmployeeIdentifier = user.EmployeeIdentifier,
            UnitName = unit == null ? null : unit.Name,
            SectorName = sector == null ? null : sector.Name
        };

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
                await db.ParticipationCertificates.Where(row => row.Id == item.Id)
                    .ExecuteUpdateAsync(update => update.SetProperty(row => row.ArchiveKey, key), token);
                done++;
            }
            catch (Exception exception) when (!token.IsCancellationRequested)
            {
                // one certificate that fails does not hold the others back; it is tried again at the next round
                logger.LogError(exception, "The certificate {CertificateId} could not be saved in the archive", item.Id);
            }
        }

        return done;
    }

    /// <summary>Moved when it was saved before; drawn again only if nothing is at the old place. False: it does not exist any more.</summary>
    private async Task<bool> PlaceAsync(CertificatePlace item, string key, CancellationToken token)
    {
        if (item.ArchiveKey is { } saved && await archive.MoveAsync(saved, key, token)) return true;
        var certificate = await store.FindAsync(item.TenantId, Guid.Empty, item.Id, PeopleScope.Everyone, token);
        if (certificate is null) return false;
        await archive.SaveAsync(key, renderer.Render(certificate), token);
        return true;
    }
}
