using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Application.Plans;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Identity.Application.Sessions;

/// <summary>
/// Whether a company's last open day has passed, counted in Brasília. The session says it, so the screen opens on what is
/// left: the panel to read, for an administrator, or the person's own certificates.
/// </summary>
public sealed class ClosedTerm(ICompanyAccessReader companies, TimeProvider clock)
{
    /// <summary>The last open day of a closed company; null while it is open, or has no term.</summary>
    public async Task<DateOnly?> UntilAsync(TenantId company, CancellationToken cancellationToken)
    {
        var term = await companies.GetAsync(company.Value, cancellationToken);
        return term.IsClosed(Brasilia.Today(clock)) ? term.Until : null;
    }
}
