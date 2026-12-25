using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Engagement.Application.Auditing;
using SipatOnline.Engagement.Application.Help.Counters;
using SipatOnline.Engagement.Domain.Help;

namespace SipatOnline.Engagement.Application.Help.Requests;

/// <summary>
/// One more message in a request. The same words again from the same hand a moment later change nothing, unless the
/// request had ended. Who asked may not write past the limit of messages; who answers still can, to end it. A message
/// from who asked makes it wait; one from who answers makes it answered, and is what who asked has not read yet.
/// </summary>
public sealed class HelpConversation(HelpWriting writing, IHelpRequestStore requests, IHelpEntryStore entries, AuditLines lines, HelpOptions options, TimeProvider clock)
{
    /// <summary>Inside <see cref="HelpChanges.ChangeAsync"/>, with the request found there.</summary>
    public async Task<Result<ChangeTrace>> WriteAsync(HelpAtCounter at, string? text, CancellationToken cancellationToken)
    {
        var (counter, viewer, request) = at;
        var side = counter.SideFor(viewer, request);
        if (!side.IsSuccess) return side.Error;
        // who only reads the request (the partner's manager) may end it, never speak in it
        if (at.Reader is { Asking: false, CanAnswer: false }) return HelpErrors.AnswerersOnly;
        var body = writing.Check(viewer.User, text);
        if (!body.IsSuccess) return body.Error;
        var now = clock.GetUtcNow();
        var last = await entries.LastAsync(request.Id, cancellationToken);
        if (last is not null && last.Repeats(viewer.User, side.Value, body.Value, now, options.SameWords) && !request.IsClosed) return ChangeTrace.None;
        var asking = side.Value == HelpSide.Requester;
        if (asking && await entries.CountAsync(request.Id, cancellationToken) >= HelpLimits.MaximumMessages) return HelpErrors.TooManyMessages;

        var number = await entries.AddAsync(HelpEntry.Of(request, viewer.User, side.Value, body.Value, now), cancellationToken);
        if (asking) request.Asked(now);
        else request.Answered(number, now);
        await requests.UpdateAsync(request, cancellationToken);
        return ChangeTrace.When(!asking, lines.OnRequest(HelpAuditActions.Answered(request), request));
    }
}
