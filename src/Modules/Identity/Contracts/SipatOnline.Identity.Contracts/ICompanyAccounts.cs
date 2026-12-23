using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Identity.Contracts;

/// <summary>The accounts that take care of a company or of a partner, made together with it.</summary>
public interface ICompanyAccounts
{
    /// <summary>An administrator of the company, who also takes its trainings. The id of the account, or why not.</summary>
    Task<Result<Guid>> OpenAdministratorAsync(Guid companyId, string? login, string? name, string? password, CancellationToken cancellationToken);

    /// <summary>A manager of the partner, who takes care of its companies and takes no training. The id of the account, or why not.</summary>
    Task<Result<Guid>> OpenPartnerManagerAsync(Guid partnerId, string? login, string? name, string? password, CancellationToken cancellationToken);
}
