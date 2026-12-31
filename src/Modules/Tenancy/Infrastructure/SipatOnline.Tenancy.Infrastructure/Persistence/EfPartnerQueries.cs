using Microsoft.EntityFrameworkCore;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Contracts;
using SipatOnline.Infrastructure.Persistence.Tenancy;
using SipatOnline.Infrastructure.Persistence;
using SipatOnline.Sipats.Contracts;
using SipatOnline.Tenancy.Application.Partners;
using SipatOnline.Tenancy.Application.Partners.Managers;

namespace SipatOnline.Tenancy.Infrastructure.Persistence;

/// <summary>The partners and the companies linked to them. The people and the trainings are asked of the modules that keep them, for all of them at once.</summary>
public sealed class EfPartnerQueries(PlatformDbContext db, IPublishedTrainings published, ICompanyPeople people) : IPartnerQueries
{
    public Task<string?> NameAsync(Guid partnerId, CancellationToken cancellationToken) =>
        db.Tenants.Partners().AsNoTracking().Where(tenant => tenant.Id == partnerId).Select(tenant => tenant.Name)
            .SingleOrDefaultAsync(cancellationToken);

    public async Task<PartnerApplicant?> FindAsync(Guid partnerId, CancellationToken cancellationToken)
    {
        var partner = await db.Tenants.Partners().AsNoTracking().Where(tenant => tenant.Id == partnerId)
            .Select(tenant => new { tenant.Key, tenant.Name, tenant.Cnpj, tenant.Contact, tenant.IsActive, tenant.AwaitingApproval })
            .SingleOrDefaultAsync(cancellationToken);
        if (partner is null || !(await people.FirstAsync([partnerId], cancellationToken)).TryGetValue(partnerId, out var manager)) return null;
        return new PartnerApplicant(partner.Key, partner.Name, partner.Cnpj, partner.Contact, partner.IsActive, partner.AwaitingApproval, manager.Name, manager.Login);
    }

    public Task<bool> HasDemoAsync(Guid partnerId, CancellationToken cancellationToken) =>
        db.Tenants.AnyAsync(tenant => tenant.IsDemo && tenant.PartnerId == partnerId, cancellationToken);

    public async Task<IReadOnlyList<PartnerOverview>> ListAsync(CancellationToken cancellationToken)
    {
        var partners = await db.Tenants.Partners().AsNoTracking()
            .OrderBy(partner => partner.Name).ThenBy(partner => partner.Id)
            .Select(partner => new
            {
                partner.Id,
                partner.Key,
                partner.Name,
                partner.Cnpj,
                partner.LogoReference,
                partner.IsActive,
                partner.CreatedAt,
                partner.AwaitingApproval,
                partner.Contact,
                Companies = db.Tenants.Where(company => company.PartnerId == partner.Id).Select(company => company.Id).ToList()
            })
            .ToListAsync(cancellationToken);
        var counted = await people.CountAsync([.. partners.SelectMany(partner => partner.Companies.Append(partner.Id))], cancellationToken);
        // who asked on the site and waits: the operation reads who asked and the e-mail they enter with, to decide
        var asked = await people.FirstAsync([.. partners.Where(partner => partner.AwaitingApproval).Select(partner => partner.Id)], cancellationToken);
        return [.. partners.Select(partner =>
        {
            var manager = asked.GetValueOrDefault(partner.Id);
            return new PartnerOverview(partner.Id, partner.Key, partner.Name, partner.Cnpj, partner.LogoReference, partner.IsActive, partner.Companies.Count,
                partner.Companies.Sum(company => counted.GetValueOrDefault(company)?.Participants ?? 0), counted.GetValueOrDefault(partner.Id)?.Managers ?? 0,
                partner.CreatedAt, partner.AwaitingApproval, partner.Contact, manager?.Name, manager?.Login);
        })];
    }

    public async Task<IReadOnlyList<PartnerManagerContact>?> ManagersAsync(Guid partnerId, CancellationToken cancellationToken) =>
        await NameAsync(partnerId, cancellationToken) is null
            ? null
            : [.. (await people.ManagersAsync(partnerId, cancellationToken)).Select(manager => new PartnerManagerContact(manager.Name, manager.Login, manager.Email))];

    public async Task<IReadOnlyList<PartnerCompanyCard>> CompaniesAsync(Guid partnerId, DateTimeOffset now, CancellationToken cancellationToken)
    {
        var companies = await db.Tenants.Companies().AsNoTracking()
            .Where(tenant => tenant.PartnerId == partnerId)
            .OrderBy(company => company.Name).ThenBy(company => company.Id)
            .Select(tenant => new { tenant.Id, tenant.Key, tenant.Name, tenant.LogoReference, tenant.Plan, tenant.MaxPeople, tenant.IsActive, tenant.IsDemo })
            .ToListAsync(cancellationToken);
        Guid[] ids = [.. companies.Select(company => company.Id)];
        var counted = await people.CountAsync(ids, cancellationToken);
        var trainings = (await published.OfAsync(ids, cancellationToken))
            .Where(item => item.StartsAt <= now)
            .GroupBy(item => item.CompanyId)
            .ToDictionary(group => group.Key, group =>
                group.Where(item => item.EndsAt > CompanyAccess.EndedBy(now)).OrderBy(item => item.EndsAt).FirstOrDefault()
                ?? group.OrderByDescending(item => item.EndsAt).First());

        return [.. companies.Select(company =>
        {
            var training = trainings.GetValueOrDefault(company.Id);
            return new PartnerCompanyCard(company.Id, company.Key, company.Name, company.LogoReference, CompanyCapabilities.PlanOf(company.Plan).ToString(),
                counted.GetValueOrDefault(company.Id)?.Participants ?? 0, company.MaxPeople, training?.Title, training?.StartsAt, training?.EndsAt,
                company.IsActive, company.IsDemo);
        })];
    }
}
