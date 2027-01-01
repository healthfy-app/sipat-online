using SipatOnline.Tenancy.Application.Partners.Managers;

namespace SipatOnline.Tenancy.Application.Partners;

/// <summary>What the panel of a partner reads.</summary>
public interface IPartnerQueries
{
    /// <summary>The partner's name, or null when that tenant is not a partner.</summary>
    Task<string?> NameAsync(Guid partnerId, CancellationToken cancellationToken);

    /// <summary>The partner and who asked for it, for the e-mails about it. Null when it is not there, or nobody manages it.</summary>
    Task<PartnerApplicant?> FindAsync(Guid partnerId, CancellationToken cancellationToken);

    /// <summary>Whether the partner already has its demonstration company.</summary>
    Task<bool> HasDemoAsync(Guid partnerId, CancellationToken cancellationToken);

    /// <summary>The companies linked to the partner, by name.</summary>
    Task<IReadOnlyList<PartnerCompanyCard>> CompaniesAsync(Guid partnerId, DateTimeOffset now, CancellationToken cancellationToken);

    /// <summary>Every partner, by name, with its companies, their people and its managers.</summary>
    Task<IReadOnlyList<PartnerOverview>> ListAsync(CancellationToken cancellationToken);

    /// <summary>The managers counted on the partner's line of that list, by name. Null when that tenant is not a partner.</summary>
    Task<IReadOnlyList<PartnerManagerContact>?> ManagersAsync(Guid partnerId, CancellationToken cancellationToken);
}
