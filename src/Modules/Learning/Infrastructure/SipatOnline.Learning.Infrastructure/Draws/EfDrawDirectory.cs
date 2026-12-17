using Microsoft.EntityFrameworkCore;
using SipatOnline.Infrastructure;
using SipatOnline.Learning.Application.Draws;
using SipatOnline.Sipats.Domain.Sipats;

namespace SipatOnline.Learning.Infrastructure.Draws;

/// <summary>What the draw reads of the company: its switch, its published trainings, its units and its active people.</summary>
public sealed class EfDrawDirectory(PlatformDbContext db) : IDrawDirectory
{
    public Task<bool> IsOnAsync(Guid tenantId, CancellationToken cancellationToken) =>
        db.Tenants.AsNoTracking().AnyAsync(tenant => tenant.Id == tenantId && tenant.DrawEnabled, cancellationToken);

    public async Task<IReadOnlyList<DrawTraining>> TrainingsAsync(Guid tenantId, CancellationToken cancellationToken) =>
        await db.SipatEvents.AsNoTracking().OfCompany(tenantId).Where(training => training.Status == SipatEventStatus.Published)
            .Select(training => new DrawTraining(training.Id, training.Title, training.StartsAt, training.EndsAt))
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<DrawUnit>> UnitsAsync(Guid tenantId, CancellationToken cancellationToken) =>
        await db.CompanyUnits.AsNoTracking().OfCompany(tenantId).Where(unit => unit.IsActive).OrderBy(unit => unit.Name)
            .Select(unit => new DrawUnit(unit.Id, unit.Name))
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyDictionary<Guid, DrawPerson>> PeopleAsync(Guid tenantId, IReadOnlyCollection<Guid> personIds, CancellationToken cancellationToken)
    {
        if (personIds.Count == 0) return new Dictionary<Guid, DrawPerson>();
        var ids = personIds.ToArray();
        var people = await db.Users.AsNoTracking().OfCompany(tenantId).Where(user => user.IsActive && ids.Contains(user.Id))
            .Select(user => new { user.Id, user.DisplayName, user.UnitId, user.SectorId })
            .ToListAsync(cancellationToken);
        var units = await db.CompanyUnits.AsNoTracking().OfCompany(tenantId).ToDictionaryAsync(unit => unit.Id, unit => unit.Name, cancellationToken);
        var sectors = await db.CompanySectors.AsNoTracking().OfCompany(tenantId).ToDictionaryAsync(sector => sector.Id, sector => sector.Name, cancellationToken);
        return people.ToDictionary(person => person.Id, person => new DrawPerson(person.Id, person.DisplayName, person.UnitId,
            person.UnitId is { } unit ? units.GetValueOrDefault(unit) : null,
            person.SectorId is { } sector ? sectors.GetValueOrDefault(sector) : null));
    }
}
