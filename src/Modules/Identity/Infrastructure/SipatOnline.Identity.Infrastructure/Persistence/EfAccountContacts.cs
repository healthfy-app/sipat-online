using Microsoft.EntityFrameworkCore;
using SipatOnline.Identity.Contracts;
using SipatOnline.Infrastructure.Persistence;

namespace SipatOnline.Identity.Infrastructure.Persistence;

public sealed class EfAccountContacts(PlatformDbContext db) : IAccountContacts
{
    public Task<AccountContact?> FindAsync(Guid accountId, CancellationToken cancellationToken) =>
        db.Users.AsNoTracking().Where(user => user.Id == accountId)
            .Select(user => new AccountContact(user.DisplayName, user.EmployeeIdentifier, user.Email)).SingleOrDefaultAsync(cancellationToken);
}
