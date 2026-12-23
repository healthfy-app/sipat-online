using Microsoft.EntityFrameworkCore;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.Infrastructure;
using SipatOnline.Infrastructure.Tenancy;
using SipatOnline.Sipats.Domain.Sipats;
using SipatOnline.Tenancy.Application.Partners;

namespace SipatOnline.Tenancy.Infrastructure.Persistence;

/// <summary>
/// The pages of a partner. Its request is at the partner's address, where the company filter would show the partner's
/// own rows: every table is read across companies (as the operation's are) and kept to the partner's companies, its scope.
/// </summary>
public sealed class EfPartnerReports(PlatformDbContext db) : IPartnerReports
{
    public async Task<IReadOnlyList<Guid>> CompanyIdsAsync(Guid partnerId, CancellationToken cancellationToken) =>
        await db.Tenants.Companies().AsNoTracking().Where(tenant => tenant.PartnerId == partnerId).Select(tenant => tenant.Id).ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<PartnerTrainingLine>> TrainingsAsync(Guid partnerId, CancellationToken cancellationToken)
    {
        var companies = (await CompaniesAsync(partnerId, cancellationToken)).ToDictionary(company => company.Id);
        var scope = CompanyScope.Of(companies.Keys);
        using var across = db.AcrossCompanies();
        var trainings = await db.SipatEvents.AsNoTracking().InScope(scope)
            .Where(item => item.Status == SipatEventStatus.Published)
            .OrderByDescending(item => item.StartsAt).ThenBy(item => item.Id)
            .Select(item => new { item.Id, item.TenantId, item.Title, item.StartsAt, item.EndsAt })
            .ToListAsync(cancellationToken);
        var trainingIds = trainings.Select(item => item.Id).ToArray();
        // who received it: someone with a day of it still theirs
        var received = await db.LearningAssignments.AsNoTracking().InScope(scope)
            .Where(assignment => assignment.RevokedAt == null)
            .Join(db.LearningTracks.AsNoTracking(), assignment => new { assignment.TenantId, assignment.TrackId },
                track => new { track.TenantId, TrackId = track.Id }, (assignment, track) => new { track.SipatEventId, assignment.ParticipantId })
            .Where(item => trainingIds.Contains(item.SipatEventId)).Distinct()
            .GroupBy(item => item.SipatEventId).Select(group => new { group.Key, Count = group.Count() })
            .ToDictionaryAsync(item => item.Key, item => item.Count, cancellationToken);
        // who finished it: the certificate is issued when the last video is watched; the scope is a second wall between companies
        var finished = await db.ParticipationCertificates.AsNoTracking().InScope(scope)
            .Where(certificate => trainingIds.Contains(certificate.SipatEventId) && !certificate.IsDemonstration)
            .Select(certificate => new { certificate.SipatEventId, certificate.ParticipantId }).Distinct()
            .GroupBy(item => item.SipatEventId).Select(group => new { group.Key, Count = group.Count() })
            .ToDictionaryAsync(item => item.Key, item => item.Count, cancellationToken);

        return trainings.Select(item =>
        {
            var company = companies[item.TenantId];
            return new PartnerTrainingLine(company.Id, company.Name, company.LogoReference, item.Id, item.Title, item.StartsAt, item.EndsAt,
                received.GetValueOrDefault(item.Id), finished.GetValueOrDefault(item.Id));
        }).ToArray();
    }

    public async Task<PartnerPeoplePage> PeopleAsync(Guid partnerId, PartnerPeopleQuery query, CancellationToken cancellationToken)
    {
        var companies = (await CompaniesAsync(partnerId, cancellationToken)).ToDictionary(company => company.Id);
        // a company that is not the partner's is asked for nothing
        var scope = CompanyScope.Of(companies.Keys).Narrow(query.CompanyId);
        using var across = db.AcrossCompanies();
        var participant = PlatformRoles.Participant.ToUpperInvariant();
        var administrator = PlatformRoles.ClientAdmin.ToUpperInvariant();
        var people = db.Users.AsNoTracking().InScope(scope)
            .Where(user => db.UserRoles.Any(link => link.UserId == user.Id && db.Roles.Any(role => role.Id == link.RoleId && role.NormalizedName == participant)));
        if (query.Search is { } search)
        {
            var words = search.ToLower();
            people = people.Where(user => user.DisplayName.ToLower().Contains(words) || user.EmployeeIdentifier.ToLower().Contains(words));
        }

        var total = await people.CountAsync(cancellationToken);
        var page = await people.OrderBy(user => user.DisplayName).ThenBy(user => user.EmployeeIdentifier).ThenBy(user => user.Id)
            .Skip((query.Page - 1) * query.PageSize).Take(query.PageSize)
            .Select(user => new
            {
                user.Id,
                user.DisplayName,
                user.EmployeeIdentifier,
                Company = user.TenantId!.Value,
                user.UnitId,
                user.IsActive,
                Administrator = db.UserRoles.Any(link => link.UserId == user.Id && db.Roles.Any(role => role.Id == link.RoleId && role.NormalizedName == administrator)),
            })
            .ToListAsync(cancellationToken);
        var unitIds = page.Where(item => item.UnitId != null).Select(item => item.UnitId!.Value).Distinct().ToArray();
        var units = await db.CompanyUnits.AsNoTracking().Where(unit => unitIds.Contains(unit.Id))
            .ToDictionaryAsync(unit => unit.Id, unit => unit.Name, cancellationToken);

        return new PartnerPeoplePage(total, query.Page, query.PageSize, page.Select(item => new PartnerPerson(item.Id, item.DisplayName,
            item.EmployeeIdentifier, item.Company, companies[item.Company].Name, item.UnitId is { } unit ? units.GetValueOrDefault(unit) : null,
            item.Administrator, item.IsActive)).ToArray());
    }

    /// <summary>The partner's companies, by name: what every page is kept to.</summary>
    private async Task<IReadOnlyList<(Guid Id, string Name, string? LogoReference)>> CompaniesAsync(Guid partnerId, CancellationToken cancellationToken) =>
        (await db.Tenants.Companies().AsNoTracking().Where(tenant => tenant.PartnerId == partnerId)
            .OrderBy(tenant => tenant.Name).ThenBy(tenant => tenant.Id)
            .Select(tenant => new { tenant.Id, tenant.Name, tenant.LogoReference })
            .ToListAsync(cancellationToken))
        .Select(tenant => (tenant.Id, tenant.Name, tenant.LogoReference))
        .ToArray();
}
