using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Tenancy.Application.Companies;

/// <summary>
/// The steps of every change the operation makes to a company's settings: who asks is known, the company is found, the
/// settings are changed, and the change is kept with its line in the history, both or neither. Each use case only says what
/// changes (<see cref="CompanyChange"/>).
/// </summary>
public sealed class CompanyDesk(OperationDesk operation, ICompanySettingsStore companies)
{
    /// <summary>The company as it is after the change. One that already was as asked is not saved, and leaves no line.</summary>
    public async Task<Result<CompanySettings>> ChangeAsync(Guid companyId, CompanyChange change, CancellationToken cancellationToken)
    {
        if (!operation.IsAsking) return change.Forbidden;
        if (change.Invalid is { } invalid) return invalid;
        if (await companies.FindAsync(companyId, cancellationToken) is not { } company) return change.NotFound;

        var changed = change.Apply(company);
        var isKept = change.IsAlwaysRecorded || changed != company;
        if (!isKept && change.Then is null) return Result<CompanySettings>.Success(company);

        return await operation.KeepAsync(
            async token =>
            {
                // a second demonstration of the same partner: refused by the database, answered as a conflict
                if (isKept && await companies.TrySaveAsync(changed, token) is { IsSuccess: false } refused) return refused.Error;
                if (change.Then is { } then) await then(token);
                return Result<CompanySettings>.Success(changed);
            },
            (lines, _) => isKept ? [lines.In(new TenantId(company.Id), change.Action, CompanyAuditActions.Subject, company.Id)] : [],
            cancellationToken);
    }
}
