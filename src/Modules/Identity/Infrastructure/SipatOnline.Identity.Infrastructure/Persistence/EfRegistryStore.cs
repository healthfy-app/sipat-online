using Microsoft.EntityFrameworkCore;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Application.Registry;
using SipatOnline.Identity.Domain.Registry;
using SipatOnline.Identity.Domain.Signup;
using SipatOnline.Infrastructure.Persistence;

namespace SipatOnline.Identity.Infrastructure.Persistence;

public sealed class EfRegistryStore(PlatformDbContext db, TimeProvider clock) : IRegistryStore
{
    public async Task<IReadOnlyList<RegistryEntry>> AllAsync(TenantId tenant, RegistryKind kind, CancellationToken cancellationToken) =>
        await db.CompanyList(tenant, kind).Select(row => new RegistryEntry(row.Id, row.Name, row.NameKey, row.IsActive)).ToListAsync(cancellationToken);

    public Task<RegistryEntry?> FindAsync(TenantId tenant, RegistryKind kind, Guid id, CancellationToken cancellationToken) =>
        db.CompanyList(tenant, kind).Where(row => row.Id == id)
            .Select(row => new RegistryEntry(row.Id, row.Name, row.NameKey, row.IsActive)).SingleOrDefaultAsync(cancellationToken);

    public Task<bool> NameTakenAsync(TenantId tenant, RegistryKind kind, string nameKey, Guid exceptId, CancellationToken cancellationToken) =>
        db.CompanyList(tenant, kind).AnyAsync(row => row.NameKey == nameKey && row.Id != exceptId, cancellationToken);

    public Task<bool> InUseAsync(TenantId tenant, RegistryKind kind, Guid id, CancellationToken cancellationToken)
    {
        var company = tenant.Value;
        var places = db.Users.OfCompany(company).Select(user => new { user.UnitId, user.SectorId })
            .Concat(db.SipatEventTargets.OfCompany(company).Select(target => new { target.UnitId, target.SectorId }))
            .Concat(db.SignupRoster.OfCompany(company).Where(line => line.UserId == null).Select(line => new { line.UnitId, line.SectorId }))
            .Concat(db.SignupLinks.OfCompany(company).Select(link => new { link.UnitId, link.SectorId }))
            .Concat(db.SignupRequests.OfCompany(company).Where(request => request.Status == SignupStatus.Pending).Select(request => new { request.UnitId, request.SectorId }));
        return kind == RegistryKind.Unit
            ? places.AnyAsync(place => place.UnitId == id, cancellationToken)
            : places.AnyAsync(place => place.SectorId == id, cancellationToken);
    }

    public Task<bool> AddAsync(TenantId tenant, RegistryKind kind, IReadOnlyCollection<RegistryEntry> entries, CancellationToken cancellationToken)
    {
        var now = clock.GetUtcNow();
        foreach (var entry in entries) db.AddToList(tenant, kind, entry, now);
        return db.TrySaveAsync(cancellationToken);
    }

    public async Task<bool> UpdateAsync(TenantId tenant, RegistryKind kind, IReadOnlyCollection<RegistryEntry> entries, CancellationToken cancellationToken)
    {
        var changed = entries.ToDictionary(entry => entry.Id);
        var ids = changed.Keys.ToArray();
        foreach (var row in await db.CompanyList(tenant, kind).Where(row => ids.Contains(row.Id)).ToListAsync(cancellationToken)) row.Write(changed[row.Id]);
        return await db.TrySaveAsync(cancellationToken);
    }

    // the units' sectors and who coordinates go with it, by the keys of the tables
    public Task RemoveAsync(TenantId tenant, RegistryKind kind, Guid id, CancellationToken cancellationToken) =>
        kind == RegistryKind.Unit
            ? db.CompanyUnits.OfCompany(tenant.Value).Where(unit => unit.Id == id).ExecuteDeleteAsync(cancellationToken)
            : db.CompanySectors.OfCompany(tenant.Value).Where(sector => sector.Id == id).ExecuteDeleteAsync(cancellationToken);
}
