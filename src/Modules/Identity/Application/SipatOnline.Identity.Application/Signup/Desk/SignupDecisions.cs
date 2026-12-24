using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Application.People;

namespace SipatOnline.Identity.Application.Signup.Desk;

/// <summary>
/// How a decision about who waits is taken, whichever it is: by whoever administrates some of the company, about at most
/// <see cref="SignupDeskErrors.MaximumDecisions"/> people at once, and with a line in the history for each request decided.
/// </summary>
public sealed class SignupDecisions(CompanyPeopleAccess people, AuditedChange audited, AuditLines lines)
{
    /// <summary>Runs <paramref name="decide"/> in the transaction that keeps its lines in the history, written as <paramref name="action"/>.</summary>
    public async Task<Result<SignupOutcome>> TakeAsync(
        IReadOnlyList<Guid>? chosen, string action, Func<CompanyManager, Guid[], CancellationToken, Task<Result<SignupDecided>>> decide, CancellationToken cancellationToken)
    {
        var manager = await people.ManagerAsync(cancellationToken);
        if (!manager.IsSuccess) return manager.Error;
        var ids = SignupDeskErrors.Chosen(chosen);
        if (!ids.IsSuccess) return ids.Error;
        var decided = await audited.RunAsync(
            token => decide(manager.Value, ids.Value, token),
            result => [.. result.RequestIds.Select(id => lines.SignupRequest(action, id))],
            cancellationToken);
        return decided.Map(result => new SignupOutcome(result.RequestIds.Count, result.Left));
    }
}
