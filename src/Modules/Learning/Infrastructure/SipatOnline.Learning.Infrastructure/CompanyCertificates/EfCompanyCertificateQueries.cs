using Microsoft.EntityFrameworkCore;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Infrastructure.Persistence.Identity;
using SipatOnline.Learning.Application.CompanyCertificates;

namespace SipatOnline.Learning.Infrastructure.CompanyCertificates;

/// <summary>Reads the page of certificates: searched, counted and cut in the database.</summary>
public sealed class EfCompanyCertificateQueries(PlatformDbContext db) : ICompanyCertificateQueries
{
    /// <summary>The lists' common page: 100 lines.</summary>
    private const int Page = 100;

    public async Task<IReadOnlyList<CompanyCertificate>> ListAsync(Guid tenantId, PeopleScope scope, CancellationToken token) =>
        await (
            from certificate in db.ParticipationCertificates.AsNoTracking().OfCompany(tenantId)
            join user in db.Users.AsNoTracking().OfCompany(tenantId).Within(scope) on certificate.ParticipantId equals user.Id
            join unit in db.CompanyUnits.AsNoTracking() on user.UnitId equals (Guid?)unit.Id into units
            from unit in units.DefaultIfEmpty()
            join sector in db.CompanySectors.AsNoTracking() on user.SectorId equals (Guid?)sector.Id into sectors
            from sector in sectors.DefaultIfEmpty()
            select new CompanyCertificate(certificate.Id, user.Id, user.DisplayName, user.EmployeeIdentifier,
                user.RegistrationNumber, user.IsActive, user.UnitId, unit == null ? null : unit.Name, user.SectorId,
                sector == null ? null : sector.Name, certificate.SipatEventId, certificate.EventTitle, certificate.IssuedAt,
                certificate.IsDemonstration, certificate.ArchiveKey != null)).ToArrayAsync(token);

    public async Task<CertificatePeople> PeopleAsync(Guid tenantId, CertificateFilter filter, int skip, CancellationToken token)
    {
        var certificates = Certificates(tenantId, filter);
        var people = People(tenantId, filter, certificates);
        var total = await people.CountAsync(token);
        var count = await certificates.CountAsync(item => people.Any(user => user.Id == item.ParticipantId), token);
        var rows = await people.OrderBy(user => user.DisplayName).ThenBy(user => user.Id).Skip(skip).Take(Page + 1)
            .Select(user => new CertificatePerson(user.Id, user.DisplayName, user.EmployeeIdentifier, user.RegistrationNumber, user.IsActive,
                db.CompanyUnits.Where(unit => unit.Id == user.UnitId).Select(unit => unit.Name).FirstOrDefault(),
                db.CompanySectors.Where(sector => sector.Id == user.SectorId).Select(sector => sector.Name).FirstOrDefault(),
                certificates.Count(item => item.ParticipantId == user.Id),
                certificates.Where(item => item.ParticipantId == user.Id).OrderByDescending(item => item.IssuedAt)
                    .Select(item => new PersonCertificate(item.Id, item.SipatEventId, item.EventTitle, item.IssuedAt, item.IsDemonstration)).First()))
            .ToListAsync(token);
        return new CertificatePeople([.. rows.Take(Page)], total, count, rows.Count > Page,
            skip > 0 ? null : await TrainingsAsync(tenantId, filter.Scope, token));
    }

    public async Task<IReadOnlyList<PersonCertificate>> OfPersonAsync(Guid tenantId, Guid participantId, Guid? training, CancellationToken token) =>
        await db.ParticipationCertificates.AsNoTracking()
            .OfCompany(tenantId).Where(item => item.ParticipantId == participantId && (training == null || item.SipatEventId == training))
            .OrderByDescending(item => item.IssuedAt)
            .Select(item => new PersonCertificate(item.Id, item.SipatEventId, item.EventTitle, item.IssuedAt, item.IsDemonstration))
            .ToArrayAsync(token);

    public async Task<IReadOnlyList<CertificateZipEntry>> ZipEntriesAsync(Guid tenantId, CertificateFilter filter, int limit, CancellationToken token)
    {
        var certificates = Certificates(tenantId, filter);
        return await (
            from certificate in certificates
            join user in People(tenantId, filter, certificates) on certificate.ParticipantId equals user.Id
            orderby user.DisplayName, certificate.IssuedAt
            select new CertificateZipEntry(certificate.Id, user.DisplayName, certificate.EventTitle,
                db.CompanyUnits.Where(unit => unit.Id == user.UnitId).Select(unit => unit.Name).FirstOrDefault(), certificate.ArchiveKey))
            .Take(limit).ToListAsync(token);
    }

    /// <summary>The trainings the page can be filtered by: the ones someone of the scope has a certificate of, whatever is being searched.</summary>
    private async Task<IReadOnlyList<CertificateTraining>> TrainingsAsync(Guid tenantId, PeopleScope scope, CancellationToken token)
    {
        var reached = db.Users.AsNoTracking().OfCompany(tenantId).Within(scope);
        var trainings = await db.ParticipationCertificates.AsNoTracking().OfCompany(tenantId)
            .Where(item => reached.Any(user => user.Id == item.ParticipantId))
            .GroupBy(item => item.SipatEventId)
            .Select(group => new CertificateTraining(group.Key, group.OrderByDescending(item => item.IssuedAt).Select(item => item.EventTitle).First()))
            .ToArrayAsync(token);
        return [.. trainings.OrderBy(item => item.Title, Portuguese.ByName)];
    }

    /// <summary>The certificates of the training chosen, or all.</summary>
    private IQueryable<ParticipationCertificateEntity> Certificates(Guid tenantId, CertificateFilter filter)
    {
        var training = filter.Training;
        return db.ParticipationCertificates.AsNoTracking().OfCompany(tenantId).Where(item => training == null || item.SipatEventId == training);
    }

    /// <summary>The people of the scope who have one of these certificates, found by the search: name, login, registration, unit or sector.</summary>
    private IQueryable<PlatformIdentityUser> People(Guid tenantId, CertificateFilter filter, IQueryable<ParticipationCertificateEntity> certificates)
    {
        var people = db.Users.AsNoTracking().OfCompany(tenantId).Within(filter.Scope)
            .Where(user => certificates.Any(item => item.ParticipantId == user.Id));
        if (string.IsNullOrWhiteSpace(filter.Search)) return people;
        var pattern = $"%{filter.Search.Trim().Replace("\\", "\\\\", StringComparison.Ordinal).Replace("%", "\\%", StringComparison.Ordinal).Replace("_", "\\_", StringComparison.Ordinal)}%";
        return people.Where(user => EF.Functions.ILike(user.DisplayName, pattern, "\\") || EF.Functions.ILike(user.EmployeeIdentifier, pattern, "\\")
            || (user.RegistrationNumber != null && EF.Functions.ILike(user.RegistrationNumber, pattern, "\\"))
            || db.CompanyUnits.Any(unit => unit.Id == user.UnitId && EF.Functions.ILike(unit.Name, pattern, "\\"))
            || db.CompanySectors.Any(sector => sector.Id == user.SectorId && EF.Functions.ILike(sector.Name, pattern, "\\")));
    }
}
