namespace SipatOnline.Tenancy.Application.Orders.Renewals;

/// <summary>The name and e-mail of a person of the panel, read where the people are kept.</summary>
public interface IRenewalContacts
{
    /// <summary>Null when there is nobody signed in, or nobody with that id.</summary>
    Task<(string Name, string? Email)?> FindAsync(string? userId, CancellationToken cancellationToken);
}
