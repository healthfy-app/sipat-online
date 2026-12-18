namespace SipatOnline.Tenancy.Application.Partners;

/// <summary>What the panel of a partner reads.</summary>
public interface IPartnerQueries
{
    /// <summary>The partner's name, or null when that tenant is not a partner.</summary>
    Task<string?> NameAsync(Guid partnerId, CancellationToken cancellationToken);

    /// <summary>The companies linked to the partner, by name.</summary>
    Task<IReadOnlyList<PartnerCompanyCard>> CompaniesAsync(Guid partnerId, DateTimeOffset now, CancellationToken cancellationToken);

    /// <summary>Every partner, by name, with its companies, their people and its managers.</summary>
    Task<IReadOnlyList<PartnerOverview>> ListAsync(CancellationToken cancellationToken);
}
