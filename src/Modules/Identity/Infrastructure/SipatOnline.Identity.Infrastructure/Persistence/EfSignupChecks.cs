using Microsoft.EntityFrameworkCore;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Application.Signup.Desk;
using SipatOnline.Identity.Domain.Signup.Desk;
using SipatOnline.Identity.Infrastructure.Signup;
using SipatOnline.Infrastructure.Persistence;
using SipatOnline.Infrastructure.Persistence.Identity;

namespace SipatOnline.Identity.Infrastructure.Persistence;

public sealed class EfSignupChecks(PlatformDbContext db) : ISignupChecks
{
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

    public async Task<IReadOnlyList<string>> PeopleNamesAsync(TenantId tenant, PeopleScope scope, CancellationToken cancellationToken) =>
        await db.Users.OfCompany(tenant.Value).Within(scope).Select(user => user.DisplayName).ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<SignupListed>> ListedAsync(TenantId tenant, SignupSearch search, CancellationToken cancellationToken)
    {
        var users = db.Users.OfCompany(tenant.Value);
        return await (from item in SignupRequestScope.Matching(db, tenant, search)
                      join line in db.SignupRoster.OfCompany(tenant.Value) on item.RegistrationNumber equals line.RegistrationNumber
                      where line.UserId == null
                          // a login made from the name gives way to whoever has it
                          && (item.LoginGenerated || !users.Any(user => user.NormalizedEmployeeIdentifier == item.NormalizedLogin))
                          && !users.Any(user => user.RegistrationNumber == line.RegistrationNumber)
                      orderby item.CreatedAt, item.Id
                      select new SignupListed(item.Id, item.Name, item.NameKey, line.Name)).ToListAsync(cancellationToken);
    }
}
