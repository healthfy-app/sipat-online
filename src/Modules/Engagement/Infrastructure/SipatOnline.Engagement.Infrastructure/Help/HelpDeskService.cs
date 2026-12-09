using SipatOnline.Engagement.Application.Help;
using SipatOnline.Infrastructure.Help;
using SipatOnline.Infrastructure;
using Microsoft.EntityFrameworkCore;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Engagement.Infrastructure.Help;

/// <summary>
/// The administration of a company answering its people. The operation, inside the company, does what the administration
/// does, as its team. A coordinator answers the collaborators of their units.
/// </summary>
public sealed class HelpDeskService(HelpRules rules, HelpReading reading, HelpDeskAccess access) : IHelpDesk
{
    public async Task<Result<HelpDesk>> ListAsync(string? view, string? subject, string? search, int offset, CancellationToken token)
    {
        var found = await access.AnswererAsync(token);
        if (!found.IsSuccess) return Result<HelpDesk>.Failure(found.Error);
        var viewer = found.Value;
        var people = access.OfPeople(viewer).AsNoTracking();
        var counted = await people.GroupBy(item => item.Status).Select(group => new { group.Key, Count = group.Count() }).ToDictionaryAsync(item => item.Key, item => item.Count, token);
        var status = HelpReading.StatusOf(view);
        var chosen = reading.Matching(status is null ? people : people.Where(item => item.Status == status), subject, search);
        var rows = await reading.RowsAsync(HelpReading.Ordered(chosen, status), offset, companies: false, token);
        return Result<HelpDesk>.Success(new HelpDesk(viewer.Operation, new HelpCounts(counted.GetValueOrDefault(HelpStatus.Waiting),
            counted.GetValueOrDefault(HelpStatus.Answered), counted.GetValueOrDefault(HelpStatus.Closed)), rows.Items, rows.More));
    }

    public Task<Result<HelpThread>> GetAsync(long id, CancellationToken token) =>
        OnPersonAsync(id, (_, request) => Task.FromResult(Result<HelpRequestEntity>.Success(request)), token);

    public Task<Result<HelpThread>> AnswerAsync(long id, string? text, CancellationToken token) =>
        OnPersonAsync(id, (viewer, request) => rules.AddAsync(request, viewer.User, viewer.AnswersAs, text, token), token);

    public Task<Result<HelpThread>> CloseAsync(long id, CancellationToken token) =>
        OnPersonAsync(id, (viewer, request) => access.ClosedAsync(request, viewer.User, token), token);

    private async Task<Result<HelpThread>> OnPersonAsync(long id, Func<HelpViewer, HelpRequestEntity, Task<Result<HelpRequestEntity>>> act, CancellationToken token)
    {
        var found = await access.AnswererAsync(token);
        if (!found.IsSuccess) return Result<HelpThread>.Failure(found.Error);
        var viewer = found.Value;
        if (await access.OfPeople(viewer).SingleOrDefaultAsync(item => item.Id == id, token) is not { } request) return HelpRules.NotFound<HelpThread>();
        var done = await act(viewer, request);
        return !done.IsSuccess ? Result<HelpThread>.Failure(done.Error)
            : Result<HelpThread>.Success(await reading.ThreadAsync(done.Value, new HelpReader(viewer.User, Asking: false, CanAnswer: true, viewer.Operation, SeesTies: viewer.Administers), token));
    }
}
