using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Engagement.Domain.Help;

namespace SipatOnline.Engagement.Application.Help.Requests;

/// <summary>
/// Opens a request: of a person to the administration, or of the administration to the operation. The same words sent
/// again a moment later give the request that is already there; past the limit of requests waiting, nothing is opened.
/// </summary>
public sealed class HelpOpening(HelpWriting writing, IHelpRequestStore requests, IHelpDirectory directory, HelpChanges changes, HelpOptions options,
    TimeProvider clock)
{
    /// <param name="once">While the same words of the same person wait, they are the same request, however long ago they were sent.</param>
    public async Task<Result<HelpRequest>> OpenAsync(HelpViewer viewer, HelpAsk ask, bool toOperation, long? originId, CancellationToken cancellationToken,
        bool once = false)
    {
        var body = writing.Check(viewer.User, ask.Text);
        if (!body.IsSuccess) return body.Error;
        var now = clock.GetUtcNow();
        var place = await directory.PlaceNameAsync(HelpPlace.Of(ask.Page), cancellationToken);
        var matter = HelpMatter.Of(HelpSubjects.Of(ask.Subject, toOperation), body.Value, originId, place, HelpWords.Line(ask.Device));
        var request = HelpRequest.Open(new HelpRequester(viewer.Tenant, viewer.User, toOperation), matter, now);
        var since = once ? DateTimeOffset.MinValue : now - options.SameWords;
        if (await requests.RepeatedAsync(request, body.Value, since, cancellationToken) is { } same) return Result<HelpRequest>.Success(same);
        var waiting = await requests.WaitingAsync(toOperation, toOperation ? null : viewer.User, cancellationToken);
        if (waiting >= (toOperation ? HelpLimits.MaximumOfCompany : HelpLimits.MaximumOfPerson))
            return toOperation ? HelpErrors.TooManyOfCompany : HelpErrors.TooManyOfPerson;
        return await changes.OpenAsync(request, body.Value, cancellationToken);
    }
}
