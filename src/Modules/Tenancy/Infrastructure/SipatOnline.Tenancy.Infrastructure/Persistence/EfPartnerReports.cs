using Microsoft.EntityFrameworkCore;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Contracts;
using SipatOnline.Infrastructure.Persistence;
using SipatOnline.Infrastructure.Persistence.Identity;
using SipatOnline.Infrastructure.Persistence.Tenancy;
using SipatOnline.Sipats.Contracts;
using SipatOnline.Tenancy.Application.Partners;
using SipatOnline.Tenancy.Application.Partners.Trainings;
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
        Guid[] trainingIds = [.. trainings.Select(item => item.Id)];
        using var across = db.AcrossCompanies();
        var received = await CountAsync(Received(scope), trainingIds, cancellationToken);
        var finished = await CountAsync(Finished(scope), trainingIds, cancellationToken);

        return trainings.Select(item =>
        {
            var company = companies[item.CompanyId];
            return new PartnerTrainingLine(company.Id, company.Name, company.LogoReference, item.Id, item.Title, item.StartsAt, item.EndsAt,
                received.GetValueOrDefault(item.Id), finished.GetValueOrDefault(item.Id));
        }).ToArray();
    }

    public async Task<Page<PartnerTrainingPerson>> TrainingPeopleAsync(Guid partnerId, PartnerTrainingPeopleQuery query, CancellationToken cancellationToken)
    {
        var scope = CompanyScope.Of(await CompanyIdsAsync(partnerId, cancellationToken));
        using var across = db.AcrossCompanies();
        var finished = Finished(scope).Where(row => row.TrainingId == query.TrainingId);
        var rows = (query.OnlyFinished ? finished : Received(scope).Where(row => row.TrainingId == query.TrainingId))
            .Select(row => row.PersonId).Distinct()
            .Select(person => new { Id = person, FinishedAt = finished.Where(row => row.PersonId == person).Max(row => row.At) })
            .WithPeople(db, row => row.Id).Named(query.List.Words);
        var (column, down) = query.Order;
        var ordered = column switch
        {
            PartnerTrainingPersonColumn.Name => rows.By(row => row.Name, down),
            PartnerTrainingPersonColumn.Unit => rows.ByOptional(row => row.Unit, down),
            // who has yet to finish has no moment, and is before the first who did
            _ when down => rows.OrderByDescending(row => row.Fact.FinishedAt != null).ThenByDescending(row => row.Fact.FinishedAt),
            _ => rows.OrderBy(row => row.Fact.FinishedAt != null).ThenBy(row => row.Fact.FinishedAt),
        };
        return await ordered.ThenBy(row => row.Name).ThenBy(row => row.Fact.Id)
            .PageAsync(query.List.Page, row => new PartnerTrainingPerson(row.Fact.Id, row.Name, row.Login, row.Unit, row.Fact.FinishedAt), cancellationToken);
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

    /// <summary>Who received each training: someone with a day of it still theirs, once for each day.</summary>
    private IQueryable<InTraining> Received(CompanyScope scope) =>
        db.LearningAssignments.AsNoTracking().InScope(scope).Where(assignment => assignment.RevokedAt == null)
            .Join(db.LearningTracks.AsNoTracking(), assignment => new { assignment.TenantId, assignment.TrackId }, track => new { track.TenantId, TrackId = track.Id },
                (assignment, track) => new InTraining { TrainingId = track.SipatEventId, PersonId = assignment.ParticipantId });

    /// <summary>Who finished each training: the certificate is issued when the last video is watched. The scope is a second wall between companies.</summary>
    private IQueryable<InTraining> Finished(CompanyScope scope) =>
        db.ParticipationCertificates.AsNoTracking().InScope(scope).Where(certificate => !certificate.IsDemonstration)
            .Select(certificate => new InTraining { TrainingId = certificate.SipatEventId, PersonId = certificate.ParticipantId, At = certificate.IssuedAt });

    /// <summary>How many people are in each of these trainings, each one once.</summary>
    private static Task<Dictionary<Guid, int>> CountAsync(IQueryable<InTraining> people, Guid[] trainingIds, CancellationToken cancellationToken) =>
        people.Where(row => trainingIds.Contains(row.TrainingId)).Select(row => new { row.TrainingId, row.PersonId }).Distinct()
            .GroupBy(row => row.TrainingId).Select(group => new { group.Key, Count = group.Count() })
            .ToDictionaryAsync(row => row.Key, row => row.Count, cancellationToken);

    private sealed class InTraining
    {
        public required Guid TrainingId { get; init; }

        public required Guid PersonId { get; init; }

        /// <summary>When they finished it.</summary>
        public DateTimeOffset? At { get; init; }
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
