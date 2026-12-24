using SipatOnline.Tenancy.Domain.Tenants;

namespace SipatOnline.Tenancy.Application.Companies;

/// <summary>What moved a company's last open day: each change, and the renewals bought on the site.</summary>
public interface ICompanyRenewalHistory
{
    /// <summary>Puts the change in the history. It is kept by the save of the company that follows, both or neither.</summary>
    Task AddAsync(AccessChange change, CancellationToken cancellationToken);

    /// <summary>The renewals of the company bought on the site that reopened it and were not undone.</summary>
    Task<IReadOnlyList<CompanyRenewal>> SiteRenewalsAsync(Guid companyId, CancellationToken cancellationToken);

    /// <summary>
    /// The changes of the company's last open day, newest first, up to <paramref name="take"/>; with
    /// <paramref name="reopeningsOnly"/>, only the ones that opened a closed company (<see cref="AccessChange.IsReopening"/>).
    /// </summary>
    Task<IReadOnlyList<AccessChange>> ChangesAsync(Guid companyId, bool reopeningsOnly, int take, CancellationToken cancellationToken);
}
