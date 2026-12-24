using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Tenancy.Domain.Tenants;

namespace SipatOnline.Tenancy.Application.Companies;

/// <summary>
/// The operator sets, changes or clears the last day a company is open. Null is no term, and the server never makes up a date:
/// the screen is what fills in today plus 30. The store makes the access cache forget the company, so the date holds from the next request.
/// </summary>
public sealed class ChangeCompanyAccess(OperationDesk operation, ICompanySettingsStore companies, AccessDates dates)
    : IUseCase<ChangeCompanyAccessCommand, CompanySettings>
{
    /// <summary>The longest reason the operator may give for the change.</summary>
    public const int ReasonMaxLength = 200;

    public async Task<Result<CompanySettings>> HandleAsync(ChangeCompanyAccessCommand command, CancellationToken cancellationToken)
    {
        if (!operation.IsAsking) return TenancyErrors.AccessForbidden;
        if (command.Reason?.Trim().Length > ReasonMaxLength) return TenancyErrors.AccessReasonTooLong;
        if (await companies.FindAsync(command.CompanyId, cancellationToken) is not { } company) return TenancyErrors.AccessNotFound;
        if (company.AccessUntil == command.AccessUntil) return Result<CompanySettings>.Success(company);

        return await dates.MoveAsync(company, company with { AccessUntil = command.AccessUntil },
            new AccessMove(operation.Actor, AccessOrigin.Operation, Unmarked(command.Reason)), cancellationToken);
    }

    /// <summary>
    /// The reason as typed, without a "reabertura" at its end: only the server writes the mark that says a renewal. Null when
    /// nothing is left of it.
    /// </summary>
    private static string? Unmarked(string? typed)
    {
        var word = CompanyAccess.ReopeningMark.TrimStart(' ', '·');
        var reason = typed?.Trim();
        while (reason is not null && reason.EndsWith(word, StringComparison.OrdinalIgnoreCase))
            reason = reason[..^word.Length].TrimEnd().TrimEnd('·').TrimEnd();
        return string.IsNullOrEmpty(reason) ? null : reason;
    }
}
