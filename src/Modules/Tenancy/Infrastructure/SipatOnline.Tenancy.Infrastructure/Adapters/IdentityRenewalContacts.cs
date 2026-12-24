using SipatOnline.Identity.Contracts;
using SipatOnline.Tenancy.Application.Orders.Renewals;

namespace SipatOnline.Tenancy.Infrastructure.Adapters;

/// <summary>Who is at the panel, asked of the Identity module, which keeps the accounts.</summary>
public sealed class IdentityRenewalContacts(IAccountContacts accounts) : IRenewalContacts
{
    public async Task<(string Name, string? Email)?> FindAsync(string? userId, CancellationToken cancellationToken) =>
        Guid.TryParse(userId, out var id) && await accounts.FindAsync(id, cancellationToken) is { } person ? (person.Name, person.Email) : null;
}
