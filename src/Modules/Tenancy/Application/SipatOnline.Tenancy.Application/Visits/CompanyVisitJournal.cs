using SipatOnline.BuildingBlocks.Application;
using SipatOnline.Tenancy.Application.Companies;

namespace SipatOnline.Tenancy.Application.Visits;

/// <summary>
/// Who went inside a company that is not theirs (the operation, or the manager of its partner) is written down: once per
/// person and company in a working day, so the day is one line and not one per request (<see cref="IRecentVisits"/>).
/// </summary>
public sealed class CompanyVisitJournal(IRecentVisits recent, IAuditTrail audit, ICurrentActor actor, TimeProvider clock)
{
    public async Task WriteAsync(VisitCompanyCommand visit, CancellationToken cancellationToken)
    {
        var visitor = actor.UserId ?? "unknown";
        if (recent.IsKnown(visitor, visit.Company)) return;

        var by = visit.Partner is { } partner ? $"partner:{partner.Value:D}" : "operation";
        // nothing else is pending this early in the request: the line is saved on its own, also for a request that only reads
        await audit.WriteNowAsync(
            new AuditRecord(visitor, visit.Company, CompanyAuditActions.Entered, by, visit.Company.Value.ToString("D"), clock.GetUtcNow()),
            cancellationToken);
        // only once it is kept: a line that failed is tried again by the next request, and two requests at the same moment may
        // leave two lines, which is better than a day with none
        recent.Remember(visitor, visit.Company);
    }
}
