using Microsoft.EntityFrameworkCore;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Contracts;
using SipatOnline.Infrastructure.Persistence;
using SipatOnline.Infrastructure.Persistence.Tenancy;
using SipatOnline.Sipats.Contracts;
using SipatOnline.Tenancy.Application.Partners;
using SipatOnline.Tenancy.Domain.Tenants;

namespace SipatOnline.Tenancy.Infrastructure.Persistence;

/// <summary>
/// The pages of a partner. Its request is at the partner's address, where the company filter would show the partner's
/// own rows: every table is read across companies (as the operation's are) and kept to the partner's companies, its scope.
/// The trainings and the people are asked of the modules that keep them, for those companies.
/// </summary>
public sealed class EfPartnerReports(PlatformDbContext db, IPublishedTrainings published, ICompanyPeople people) : IPartnerReports
{
    public async Task<IReadOnlyList<Guid>> CompanyIdsAsync(Guid partnerId, CancellationToken cancellationToken) =>
        await db.Tenants.Companies().AsNoTracking().Where(tenant => tenant.PartnerId == partnerId).Select(tenant => tenant.Id).ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<PartnerTrainingLine>> TrainingsAsync(Guid partnerId, CancellationToken cancellationToken)
    {
        var companies = (await CompaniesAsync(partnerId, cancellationToken)).ToDictionary(company => company.Id);
        var scope = CompanyScope.Of(companies.Keys);
        var trainings = await published.OfAsync(companies.Keys, cancellationToken);
        var trainingIds = trainings.Select(item => item.Id).ToArray();
        using var across = db.AcrossCompanies();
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
            var company = companies[item.CompanyId];
            return new PartnerTrainingLine(company.Id, company.Name, company.LogoReference, item.Id, item.Title, item.StartsAt, item.EndsAt,
                received.GetValueOrDefault(item.Id), finished.GetValueOrDefault(item.Id));
        }).ToArray();
    }

    public async Task<PartnerPeoplePage> PeopleAsync(Guid partnerId, PartnerPeopleQuery query, CancellationToken cancellationToken)
    {
        var companies = (await CompaniesAsync(partnerId, cancellationToken)).ToDictionary(company => company.Id);
        // a company that is not the partner's is asked for nothing
        var asked = CompanyScope.Of(companies.Keys).Narrow(query.CompanyId).Companies ?? [];
        var order = query.Order;
        var by = order.Column switch { PartnerPeopleColumn.Unit => PeopleColumn.Unit, PartnerPeopleColumn.Status => PeopleColumn.Status, _ => PeopleColumn.Name };
        var found = await people.FindAsync(new PeopleSearch(asked, query.Search, (query.Page - 1) * query.PageSize, query.PageSize, by, order.Descending), cancellationToken);
        return new PartnerPeoplePage(found.Total, query.Page, query.PageSize, [.. found.People.Select(person => new PartnerPerson(person.Id, person.Name,
            person.Login, person.CompanyId, companies[person.CompanyId].Name, person.Unit, person.IsAdministrator, person.IsActive))]);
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
