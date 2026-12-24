using Microsoft.EntityFrameworkCore;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Application.Signup.Desk;
using SipatOnline.Identity.Domain.Signup;
using SipatOnline.Identity.Domain.Signup.Desk;
using SipatOnline.Identity.Infrastructure.Signup;
using SipatOnline.Infrastructure.Persistence;

namespace SipatOnline.Identity.Infrastructure.Persistence;

public sealed class EfSignupQueueQueries(PlatformDbContext db) : ISignupQueueQueries
{
    public async Task<SignupPulse> PulseAsync(TenantId tenant, PeopleScope scope, CancellationToken cancellationToken)
    {
        var waiting = await SignupRequestScope.Pending(db, tenant, scope).AsNoTracking()
            .GroupBy(_ => 1).Select(group => new { Count = group.Count(), Latest = group.Max(item => item.CreatedAt) }).SingleOrDefaultAsync(cancellationToken);
        return new SignupPulse(waiting?.Count ?? 0, waiting?.Latest);
    }

    public async Task<(int Total, IReadOnlyList<SignupQueueRow> Rows)> PendingAsync(
        TenantId tenant, SignupSearch search, int offset, int take, CancellationToken cancellationToken)
    {
        var matching = SignupRequestScope.Matching(db, tenant, search);
        var total = await matching.CountAsync(cancellationToken);
        if (offset >= total) return (total, []);
        var rows = await matching.OrderBy(item => item.CreatedAt).ThenBy(item => item.Id).Skip(offset).Take(take)
            .Select(item => new SignupQueueRow(item.Id, item.Name, item.NameKey, item.RegistrationNumber, item.Email, item.Phone, item.UnitId, item.SectorId,
                item.Login, item.NormalizedLogin, item.LoginGenerated, item.LinkId, item.LinkName, item.CreatedAt, item.PictureVersion))
            .ToListAsync(cancellationToken);
        return (total, rows);
    }

    public Task<bool> HasRosterAsync(TenantId tenant, CancellationToken cancellationToken) => db.SignupRoster.OfCompany(tenant.Value).AnyAsync(cancellationToken);

    public Task<Guid?> DoorIdAsync(TenantId tenant, CancellationToken cancellationToken) =>
        db.SignupLinks.AsNoTracking().OfCompany(tenant.Value).Where(item => item.AtLogin).Select(item => (Guid?)item.Id).SingleOrDefaultAsync(cancellationToken);

    public async Task<SignupPlaceNames> PlaceNamesAsync(TenantId tenant, IReadOnlyCollection<Guid> unitIds, IReadOnlyCollection<Guid> sectorIds,
        CancellationToken cancellationToken)
    {
        var units = unitIds.ToArray();
        var sectors = sectorIds.ToArray();
        return new(
            units.Length == 0 ? new Dictionary<Guid, string>() : await db.CompanyUnits.AsNoTracking().OfCompany(tenant.Value).Where(item => units.Contains(item.Id))
                .Select(item => new { item.Id, item.Name }).ToDictionaryAsync(item => item.Id, item => item.Name, cancellationToken),
            sectors.Length == 0 ? new Dictionary<Guid, string>() : await db.CompanySectors.AsNoTracking().OfCompany(tenant.Value).Where(item => sectors.Contains(item.Id))
                .Select(item => new { item.Id, item.Name }).ToDictionaryAsync(item => item.Id, item => item.Name, cancellationToken));
    }

    public Task<byte[]?> PictureAsync(Guid requestId, TenantId? tenant, PeopleScope scope, CancellationToken cancellationToken) =>
        SignupRequestScope.Within(db.SignupRequests.AsNoTracking().InScope(CompanyScope.Every.Narrow(tenant?.Value))
                .Where(item => item.Id == requestId && item.Status == SignupStatus.Pending), scope)
            .Select(item => item.Picture).SingleOrDefaultAsync(cancellationToken);
}
