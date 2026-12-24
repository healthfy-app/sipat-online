using Microsoft.EntityFrameworkCore;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Application.Signup.Desk;
using SipatOnline.Infrastructure.Persistence;

namespace SipatOnline.Identity.Infrastructure.Persistence;

public sealed class EfSignupChecks(PlatformDbContext db) : ISignupChecks
{
    public async Task<IReadOnlyList<SignupKnownPerson>> KnownPeopleAsync(TenantId tenant, CancellationToken cancellationToken) =>
        await db.Users.AsNoTracking().OfCompany(tenant.Value)
            .Select(user => new SignupKnownPerson(user.DisplayName, user.NormalizedEmployeeIdentifier, user.RegistrationNumber, user.UnitId)).ToListAsync(cancellationToken);

    public async Task<SignupTaken> TakenAsync(
        TenantId tenant, IReadOnlyCollection<string> logins, IReadOnlyCollection<string> registrations, CancellationToken cancellationToken)
    {
        var (asked, numbers) = (logins.ToArray(), registrations.ToArray());
        var users = db.Users.OfCompany(tenant.Value);
        return new SignupTaken(
            (await users.Where(user => asked.Contains(user.NormalizedEmployeeIdentifier))
                .Select(user => user.NormalizedEmployeeIdentifier).ToListAsync(cancellationToken)).ToHashSet(StringComparer.Ordinal),
            (await users.Where(user => user.RegistrationNumber != null && numbers.Contains(user.RegistrationNumber))
                .Select(user => user.RegistrationNumber!).ToListAsync(cancellationToken)).ToHashSet(StringComparer.Ordinal));
    }

    public async Task<IReadOnlyDictionary<string, SignupRosterMatch>> RosterLinesAsync(
        TenantId tenant, IReadOnlyCollection<string> registrations, CancellationToken cancellationToken)
    {
        var numbers = registrations.ToArray();
        return await db.SignupRoster.OfCompany(tenant.Value).Where(line => numbers.Contains(line.RegistrationNumber))
            .Select(line => new { line.RegistrationNumber, Match = new SignupRosterMatch(line.Name, line.UserId) })
            .ToDictionaryAsync(line => line.RegistrationNumber, line => line.Match, StringComparer.Ordinal, cancellationToken);
    }
}
