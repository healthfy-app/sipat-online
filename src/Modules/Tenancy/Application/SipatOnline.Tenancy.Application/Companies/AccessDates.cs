using System.Globalization;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Tenancy.Application.Companies;

/// <summary>
/// Moves the last day a company is open, for everybody who does: the purchase that opens it, another SIPAT and its undoing,
/// and the operation by hand. The day, its place in the history (<see cref="ICompanyRenewalHistory"/>) and the audit line are
/// kept together, inside the transaction of whoever calls or in one of its own.
/// </summary>
public sealed class AccessDates(ICompanySettingsStore companies, ICompanyRenewalHistory history, AuditedChange audited, TimeProvider clock)
{
    /// <summary>The thirty days of a company that opens today, counted in Brasília. One that has a date already keeps it.</summary>
    public async Task FirstDaysAsync(Guid companyId, string actor, CancellationToken cancellationToken)
    {
        if (await companies.FindAsync(companyId, cancellationToken) is not { AccessUntil: null } company) return;
        await MoveAsync(company, company with { AccessUntil = CompanyAccess.FirstUntil(Brasilia.Today(clock)) },
            new AccessMove(actor, AccessOrigin.Purchase), cancellationToken);
    }

    /// <summary>The company as it is after the change. A renewal changes its plan and its limit of people with the day, each with a line of its own.</summary>
    public Task<Result<CompanySettings>> MoveAsync(CompanySettings before, CompanySettings after, AccessMove move, CancellationToken cancellationToken)
    {
        var change = new AccessChange(before.Id, before.AccessUntil, after.AccessUntil, clock.GetUtcNow(), move.Actor, move.Origin, move.Reason,
            // the renewals bought on the site are counted by their orders
            IsReopening: move.Origin == AccessOrigin.Operation && CompanyAccess.Reopens(before.AccessUntil, after.AccessUntil, Brasilia.Today(clock)));
        return audited.RunAsync(
            async token =>
            {
                // it waits for the save of the company, and goes to the database with it
                await history.AddAsync(change, token);
                await companies.SaveAsync(after, token);
                return Result<CompanySettings>.Success(after);
            },
            _ => Lines(change, before, after), cancellationToken);
    }

    private static IReadOnlyList<AuditRecord> Lines(AccessChange change, CompanySettings before, CompanySettings after)
    {
        var lines = new List<AuditRecord> { Line(CompanyAccess.ChangedAction, change.Detail) };
        if (before.Plan != after.Plan) lines.Add(Line(CompanyAuditActions.PlanChanged, $"{before.Plan}→{after.Plan} · {change.Note}"));
        if (before.MaxPeople != after.MaxPeople)
            lines.Add(Line(CompanyAuditActions.PeopleLimitChanged, $"{People(before.MaxPeople)}→{People(after.MaxPeople)} · {change.Note}"));
        return lines;

        AuditRecord Line(string action, string detail) => CompanyLine.Of(change.Actor, change.CompanyId, action, change.At, detail);
    }

    private static string People(int? people) => people?.ToString(CultureInfo.InvariantCulture) ?? "sem limite";
}
