using Microsoft.EntityFrameworkCore;
using SipatOnline.Identity.Contracts;
using SipatOnline.Infrastructure.Persistence.Identity;
using SipatOnline.Infrastructure.Persistence.Identity.Profile;
using SipatOnline.Infrastructure.Persistence.Tenancy;
using SipatOnline.Learning.Application.Draws;
using SipatOnline.Learning.Application.Draws.Board;
using SipatOnline.Learning.Domain.Draws;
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
        var units = await db.CompanyUnits.OfCompany(tenantId).NamesAsync(cancellationToken);
        var sectors = await db.CompanySectors.OfCompany(tenantId).NamesAsync(cancellationToken);
        // which photo each one has, never the photo itself
        var pictures = await db.UserPictures.AsNoTracking().OfCompany(tenantId).Where(picture => ids.Contains(picture.UserId))
            .Select(picture => new { picture.UserId, picture.Version }).ToDictionaryAsync(picture => picture.UserId, picture => picture.Version, cancellationToken);
        return people.ToDictionary(person => person.Id, person => new DrawPerson(person.Id, person.DisplayName, person.UnitId,
            person.UnitId is { } unit ? units.GetValueOrDefault(unit) : null,
            person.SectorId is { } sector ? sectors.GetValueOrDefault(sector) : null,
            pictures.TryGetValue(person.Id, out var version) ? ProfilePictureAddress.Of(person.Id, version) : null));
    }
}
