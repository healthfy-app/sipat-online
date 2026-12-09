using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Engagement.Domain.Help;

namespace SipatOnline.Engagement.Application.Help;

/// <summary>
/// Opens a request: of a person to the administration, or of the administration to the operation. The same words sent
/// again a moment later give the request that is already there; past the limit of requests waiting, nothing is opened.
/// </summary>
public sealed class HelpOpening(HelpWriting writing, IHelpRequestStore requests, IHelpDirectory directory, HelpRecords records, HelpOptions options,
    TimeProvider clock)
{
    public async Task<Result<HelpRequest>> OpenAsync(HelpViewer viewer, HelpAsk ask, bool toOperation, long? originId, CancellationToken cancellationToken)
    {
        var body = writing.Check(viewer.User, ask.Text);
        if (!body.IsSuccess) return Result<HelpRequest>.Failure(body.Error);
        var now = clock.GetUtcNow();
        var place = await directory.PlaceNameAsync(HelpPlace.Of(ask.Page), cancellationToken);
        var request = HelpRequest.Open(viewer.Tenant, viewer.User, toOperation, originId, HelpSubjects.Of(ask.Subject, toOperation), body.Value, place,
            HelpWords.Line(ask.Device), now);
        if (await requests.RepeatedAsync(request, body.Value, now - options.SameWords, cancellationToken) is { } same) return Result<HelpRequest>.Success(same);
        var waiting = await requests.WaitingAsync(toOperation, toOperation ? null : viewer.User, cancellationToken);
        if (waiting >= (toOperation ? HelpLimits.MaximumOfCompany : HelpLimits.MaximumOfPerson))
            return Result<HelpRequest>.Failure(toOperation ? HelpErrors.TooManyOfCompany : HelpErrors.TooManyOfPerson);

        await records.OpenedAsync(request, body.Value, cancellationToken);
        return Result<HelpRequest>.Success(request);
    }
}
