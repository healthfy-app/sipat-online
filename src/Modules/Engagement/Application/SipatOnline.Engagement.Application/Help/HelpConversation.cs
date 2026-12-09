using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Engagement.Domain.Help;

namespace SipatOnline.Engagement.Application.Help;

/// <summary>
/// One more message in a request. The same words again from the same hand a moment later change nothing, unless the
/// request had ended. Who asked may not write past the limit of messages; who answers still can, to end it.
/// </summary>
public sealed class HelpConversation(HelpWriting writing, IHelpEntryStore entries, HelpRecords records, HelpOptions options, TimeProvider clock)
{
    public async Task<Result<HelpRequest>> WriteAsync(HelpRequest request, Guid author, HelpSide side, string? text, CancellationToken cancellationToken)
    {
        var body = writing.Check(author, text);
        if (!body.IsSuccess) return Result<HelpRequest>.Failure(body.Error);
        var now = clock.GetUtcNow();
        var last = await entries.LastAsync(request.Id, cancellationToken);
        if (last is not null && last.Repeats(author, side, body.Value, now, options.SameWords) && !request.IsClosed) return Result<HelpRequest>.Success(request);
        if (side == HelpSide.Requester && await entries.CountAsync(request.Id, cancellationToken) >= HelpLimits.MaximumMessages)
            return Result<HelpRequest>.Failure(HelpErrors.TooManyMessages);

        await records.WrittenAsync(request, HelpEntry.Of(request, author, side, body.Value, now), cancellationToken);
        return Result<HelpRequest>.Success(request);
    }
}
