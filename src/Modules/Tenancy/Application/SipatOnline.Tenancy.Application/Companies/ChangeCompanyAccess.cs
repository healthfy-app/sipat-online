using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Tenancy.Application.Companies;

/// <summary>
/// The operator sets, changes or clears the last day a company is open. Null is no term, and the server never makes up a date:
/// the screen is what fills in today plus 30. The store makes the access cache forget the company, so the date holds from the next request.
/// </summary>
public sealed class ChangeCompanyAccess(OperationDesk operation, ICompanySettingsStore companies, TimeProvider clock)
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

        var changed = company with { AccessUntil = command.AccessUntil };
        var kept = await operation.KeepAsync(
            token => companies.SaveAsync(changed, token),
            lines => lines.In(new TenantId(company.Id), CompanyAccess.ChangedAction, CompanyAuditActions.Subject, company.Id, Detail(company.AccessUntil, command)),
            cancellationToken);
        return kept.Map(_ => changed);
    }

    /// <summary>
    /// "old→new" as yyyy-MM-dd, "sem prazo" for no term, the reason after a dot when there is one, and the mark of a
    /// reopening when a closed company is open again from today.
    /// </summary>
    private string Detail(DateOnly? old, ChangeCompanyAccessCommand command)
    {
        var reason = Unmarked(command.Reason);
        var reopens = CompanyAccess.Reopens(old, command.AccessUntil, Brasilia.Today(clock));
        return AccessDetail.Of(old, command.AccessUntil) + (string.IsNullOrEmpty(reason) ? "" : $" · {reason}") + (reopens ? CompanyAccess.ReopeningMark : "");
    }

    /// <summary>The reason as typed, without a "reabertura" at its end: only the server writes the mark that counts a renewal.</summary>
    private static string? Unmarked(string? typed)
    {
        var word = CompanyAccess.ReopeningMark.TrimStart(' ', '·');
        var reason = typed?.Trim();
        while (reason is not null && reason.EndsWith(word, StringComparison.OrdinalIgnoreCase))
            reason = reason[..^word.Length].TrimEnd().TrimEnd('·').TrimEnd();
        return reason;
    }
}
