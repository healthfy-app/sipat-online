using Microsoft.EntityFrameworkCore;
using SipatOnline.Infrastructure.Persistence;
using SipatOnline.Tenancy.Application.Orders;

namespace SipatOnline.Tenancy.Infrastructure.Persistence;

/// <summary>The name and e-mail of a person, from the accounts of the platform.</summary>
public sealed class EfRenewalContacts(PlatformDbContext db) : IRenewalContacts
{
    public async Task<(string Name, string? Email)?> FindAsync(string? userId, CancellationToken cancellationToken)
    {
        if (!Guid.TryParse(userId, out var id)) return null;
        var person = await db.Users.AsNoTracking().Where(user => user.Id == id)
            .Select(user => new { user.DisplayName, user.Email }).FirstOrDefaultAsync(cancellationToken);
        return person is null ? null : (person.DisplayName, person.Email);
    }
}
