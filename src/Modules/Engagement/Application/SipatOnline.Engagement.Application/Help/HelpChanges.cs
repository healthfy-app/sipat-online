using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Engagement.Application.Auditing;
using SipatOnline.Engagement.Application.Help.Counters;
using SipatOnline.Engagement.Domain.Help;

namespace SipatOnline.Engagement.Application.Help;

/// <summary>How what happens to a request is kept: the request, what was said and its line in the history together, or nothing.</summary>
public sealed class HelpChanges(HelpCounters counters, IHelpRequestStore requests, IHelpEntryStore entries, AuditedChange changes, AuditLines lines)
{
    /// <summary>Keeps a new request, with what was asked in it.</summary>
    public Task<Result<HelpRequest>> OpenAsync(HelpRequest request, string body, CancellationToken cancellationToken) =>
        changes.RunAsync(
            async token =>
            {
                await requests.AddAsync(request, token);
                await entries.AddAsync(HelpEntry.Of(request, request.RequesterId, HelpSide.Requester, body, request.OpenedAt), token);
                return Result<HelpRequest>.Success(request);
            },
            // who forgot the password asks without being signed in: the request, and its line, are theirs all the same
            opened => lines.OnRequest(HelpAuditActions.Opened(opened), opened) with { ActorId = opened.RequesterId.ToString("D") },
            cancellationToken);

    /// <summary>
    /// Changes a request that one side of the help reaches, and gives it as it was left. It is held from when it is found,
    /// so two people writing in it (or closing it) at the same moment go one after the other.
    /// </summary>
    public async Task<Result<HelpAtCounter>> ChangeAsync(HelpCounter side, long id, Func<HelpAtCounter, CancellationToken, Task<Result<ChangeTrace>>> change,
        CancellationToken cancellationToken)
    {
        var kept = await changes.RunAsync(
            token => counters.HoldAsync(side, id, token).Then(async at => (await change(at, token)).Map(trace => (At: at, Trace: trace))),
            left => left.Trace.Lines,
            cancellationToken);
        return kept.Map(left => left.At);
    }
}
