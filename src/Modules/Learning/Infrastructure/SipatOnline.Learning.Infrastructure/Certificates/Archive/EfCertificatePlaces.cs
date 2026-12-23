using Microsoft.EntityFrameworkCore;
using SipatOnline.Learning.Application.Certificates.Archive;

namespace SipatOnline.Learning.Infrastructure.Certificates.Archive;

public sealed class EfCertificatePlaces(PlatformDbContext db) : ICertificatePlaces
{
    // a partial index keeps this search to the certificates not saved yet
    public async Task<IReadOnlyList<CertificatePlace>> NotSavedAsync(CancellationToken token) =>
        await Places(db.ParticipationCertificates.AsNoTracking().Where(certificate => certificate.ArchiveKey == null)).ToListAsync(token);

    public async Task<IReadOnlyList<CertificatePlace>> SavedAsync(int skip, int take, CancellationToken token) =>
        await Places(db.ParticipationCertificates.AsNoTracking().Where(certificate => certificate.ArchiveKey != null)
            .OrderBy(certificate => certificate.Id).Skip(skip).Take(take)).ToListAsync(token);

    public Task SetAsync(Guid certificateId, string archiveKey, CancellationToken token) =>
        db.ParticipationCertificates.Where(row => row.Id == certificateId)
            .ExecuteUpdateAsync(update => update.SetProperty(row => row.ArchiveKey, archiveKey), token);

    /// <summary>Only small columns: the place each certificate should be in is worked out from them.</summary>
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
}
