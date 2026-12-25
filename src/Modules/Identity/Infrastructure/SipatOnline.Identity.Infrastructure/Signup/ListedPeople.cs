using Microsoft.EntityFrameworkCore;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Domain.Signup.Roster;
using SipatOnline.Infrastructure.Persistence;

namespace SipatOnline.Identity.Infrastructure.Signup;

/// <summary>The lines of a company's HR list, as who signs up is compared with them.</summary>
internal static class ListedPeople
{
    /// <summary>The lines with these registrations. A place the company put away since is as if the line had none: nobody new goes to it.</summary>
    public static async Task<IReadOnlyList<ListedPerson>> ReadAsync(
        PlatformDbContext db, TenantId tenant, IReadOnlyCollection<string> registrations, CancellationToken cancellationToken)
    {
        var numbers = registrations.ToArray();
        var units = db.CompanyUnits.OfCompany(tenant.Value).Where(unit => unit.IsActive);
        var sectors = db.CompanySectors.OfCompany(tenant.Value).Where(sector => sector.IsActive);
        return await db.SignupRoster.AsNoTracking().OfCompany(tenant.Value).Where(line => numbers.Contains(line.RegistrationNumber))
            .Select(line => new ListedPerson(line.Id, line.RegistrationNumber, line.Name,
                units.Any(unit => unit.Id == line.UnitId) ? line.UnitId : null,
                sectors.Any(sector => sector.Id == line.SectorId) ? line.SectorId : null,
                line.UserId))
            .ToListAsync(cancellationToken);
    }
}
