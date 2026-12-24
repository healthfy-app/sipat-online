using SipatOnline.Tenancy.Application.Orders.Renewals;

namespace SipatOnline.Application.UnitTests.Tenancy.Fakes.Orders;

/// <summary>The people of the panel a test names, by id.</summary>
internal sealed class FakeRenewalContacts(Dictionary<string, (string Name, string? Email)> people) : IRenewalContacts
{
    public Task<(string Name, string? Email)?> FindAsync(string? userId, CancellationToken cancellationToken) =>
        Task.FromResult<(string Name, string? Email)?>(userId is not null && people.TryGetValue(userId, out var person) ? person : null);
}
