namespace SipatOnline.Tenancy.Application.Companies;

/// <summary>Reads what moved a company's last open day: the renewals bought on the site and the records of each change.</summary>
public interface ICompanyRenewalHistory
{
    /// <summary>The renewals of the company bought on the site that reopened it and were not undone.</summary>
    Task<IReadOnlyList<CompanyRenewal>> SiteRenewalsAsync(Guid companyId, CancellationToken cancellationToken);

    /// <summary>
    /// The records of the changes of the company's last open day, newest first, up to <paramref name="take"/>; with
    /// <paramref name="reopeningsOnly"/>, only the ones that end with <see cref="BuildingBlocks.Domain.CompanyAccess.ReopeningMark"/>.
    /// </summary>
    Task<IReadOnlyList<CompanyAccessChange>> ChangesAsync(Guid companyId, bool reopeningsOnly, int take, CancellationToken cancellationToken);
}
