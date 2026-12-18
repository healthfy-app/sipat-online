using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Application.Plans;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Identity.Application.Sessions;

/// <summary>
/// Whether a login that got the password right still comes in: in a company whose last open day has passed, only its
/// administrators do. Asked only after the password, so nobody learns from it whether a login exists.
/// </summary>
public sealed class ClosedCompanyLogin(ISessionQueries accounts, ICompanyAccessReader companies, TimeProvider clock)
{
    /// <summary>The refusal for this login; null when the company is open or the account administrates it.</summary>
    public async Task<DomainError?> RefusalAsync(TenantId company, string loginIdentifier, CancellationToken cancellationToken)
    {
        var term = await companies.GetAsync(company.Value, cancellationToken);
        if (!term.IsClosed(Brasilia.Today(clock))) return null;
        var account = await accounts.AccountAsync(company, loginIdentifier, cancellationToken);
        if (account?.Roles.Contains(PlatformRoles.ClientAdmin) is true) return null;
        return IdentityErrors.CompanyClosed(term.Until!.Value, await companies.NameAsync(company.Value, cancellationToken));
    }
}
