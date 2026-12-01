using Microsoft.EntityFrameworkCore;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Infrastructure.Help;

public sealed record HelpCounts(int Waiting, int Answered, int Closed);

/// <summary>What the people of the company asked: a page of it, and how many there are of each.</summary>
public sealed record HelpDesk(bool Operation, HelpCounts Counts, IReadOnlyList<HelpRow> Items, bool More);

/// <summary>What the company asked the operation, with the questions that may already answer it.</summary>
public sealed record HelpSupport(bool Operation, IReadOnlyList<HelpArticle> Faq, IReadOnlyList<HelpRow> Items, bool More);

/// <summary>
/// The administration of a company on its two sides: it answers the people of the company, and asks the operation for
/// support. What it asks is the company's, so anyone who administers it reads it and goes on. The operation, inside the
/// company, does what the administration does, as its team; it answers the support instead of asking for it. A
/// coordinator answers the collaborators of their units, and has no support to ask: they ask the administration.
/// </summary>
public sealed class HelpDeskService(PlatformDbContext db, HelpRules rules, HelpFaqService faq)
{
    public async Task<Result<HelpDesk>> ListAsync(string? view, string? subject, string? search, int offset, CancellationToken token)
    {
        var found = await AnswererAsync(token);
        if (!found.IsSuccess) return Result<HelpDesk>.Failure(found.Error);
        var viewer = found.Value;
        var people = OfPeople(viewer).AsNoTracking();
        var counted = await people.GroupBy(item => item.Status).Select(group => new { group.Key, Count = group.Count() }).ToDictionaryAsync(item => item.Key, item => item.Count, token);
        var status = HelpRules.StatusOf(view);
        var chosen = rules.Matching(status is null ? people : people.Where(item => item.Status == status), subject, search);
        var rows = await rules.RowsAsync(HelpRules.Ordered(chosen, status), offset, companies: false, token);
        return Result<HelpDesk>.Success(new HelpDesk(viewer.Operation, new HelpCounts(counted.GetValueOrDefault(HelpStatus.Waiting),
            counted.GetValueOrDefault(HelpStatus.Answered), counted.GetValueOrDefault(HelpStatus.Closed)), rows.Items, rows.More));
    }

    public Task<Result<HelpThread>> GetAsync(long id, CancellationToken token) =>
        OnPersonAsync(id, (_, request) => Task.FromResult(Result<HelpRequestEntity>.Success(request)), token);

    public Task<Result<HelpThread>> AnswerAsync(long id, string? text, CancellationToken token) =>
        OnPersonAsync(id, (viewer, request) => rules.AddAsync(request, viewer.User, viewer.AnswersAs, text, token), token);

    public Task<Result<HelpThread>> CloseAsync(long id, CancellationToken token) =>
        OnPersonAsync(id, (viewer, request) => ClosedAsync(request, viewer.User, token), token);

    public async Task<Result<HelpSupport>> SupportAsync(string? view, int offset, CancellationToken token)
    {
        var found = await AdministrationAsync(token);
        if (!found.IsSuccess) return Result<HelpSupport>.Failure(found.Error);
        var viewer = found.Value;
        var asked = ToOperation(viewer).AsNoTracking();
        asked = view switch
        {
            "open" => asked.Where(item => item.Status != HelpStatus.Closed),
            "closed" => asked.Where(item => item.Status == HelpStatus.Closed),
            _ => asked
        };
        var rows = await rules.RowsAsync(HelpRules.Ordered(asked, null), offset, companies: false, token);
        return Result<HelpSupport>.Success(new HelpSupport(viewer.Operation, await faq.ForAsync(HelpAudience.Administration, token), rows.Items, rows.More));
    }

    /// <summary>Asks the operation, on its own or about what a person of the company asked.</summary>
    public async Task<Result<HelpThread>> AskAsync(HelpAsk ask, CancellationToken token)
    {
        var found = await AdministrationAsync(token);
        if (!found.IsSuccess) return Result<HelpThread>.Failure(found.Error);
        var viewer = found.Value;
        if (viewer.Operation) return HelpRules.Forbidden<HelpThread>("O suporte é pedido pela administração da empresa.");
        if (ask.OriginId is { } originId && !await OfPeople(viewer).AsNoTracking().AnyAsync(item => item.Id == originId, token)) return HelpRules.NotFound<HelpThread>();
        return await SupportShownAsync(viewer, await rules.OpenAsync(viewer, ask, toOperation: true, ask.OriginId, token), token);
    }

    public Task<Result<HelpThread>> SupportGetAsync(long id, CancellationToken token) =>
        OnSupportAsync(id, (_, request) => Task.FromResult(Result<HelpRequestEntity>.Success(request)), token);

    public Task<Result<HelpThread>> SupportWriteAsync(long id, string? text, CancellationToken token) =>
        OnSupportAsync(id, (viewer, request) => rules.AddAsync(request, viewer.User, viewer.Operation ? HelpSide.Operation : HelpSide.Requester, text, token), token);

    public Task<Result<HelpThread>> SupportCloseAsync(long id, CancellationToken token) =>
        OnSupportAsync(id, (viewer, request) => ClosedAsync(request, viewer.User, token), token);

    public async Task<Result<bool>> SupportReadAsync(long id, long lastId, CancellationToken token)
    {
        var found = await AdministrationAsync(token);
        if (!found.IsSuccess) return Result<bool>.Failure(found.Error);
        var viewer = found.Value;
        if (await ToOperation(viewer).SingleOrDefaultAsync(item => item.Id == id, token) is not { } request) return HelpRules.NotFound<bool>();
        if (!viewer.Operation) await rules.ReadAsync(request, lastId, token);
        return Result<bool>.Success(true);
    }

    private IQueryable<HelpRequestEntity> OfPeople(HelpViewer viewer) => rules.ToAnswer(viewer.Tenant, viewer.Reach);

    private IQueryable<HelpRequestEntity> ToOperation(HelpViewer viewer) => db.HelpRequests.Where(item => item.TenantId == viewer.Tenant && item.ToOperation);

    private async Task<Result<HelpThread>> OnPersonAsync(long id, Func<HelpViewer, HelpRequestEntity, Task<Result<HelpRequestEntity>>> act, CancellationToken token)
    {
        var found = await AnswererAsync(token);
        if (!found.IsSuccess) return Result<HelpThread>.Failure(found.Error);
        var viewer = found.Value;
        if (await OfPeople(viewer).SingleOrDefaultAsync(item => item.Id == id, token) is not { } request) return HelpRules.NotFound<HelpThread>();
        var done = await act(viewer, request);
        return !done.IsSuccess ? Result<HelpThread>.Failure(done.Error)
            : Result<HelpThread>.Success(await rules.ThreadAsync(done.Value, new HelpReader(viewer.User, Asking: false, CanAnswer: true, viewer.Operation, SeesTies: viewer.Administers), token));
    }

    private async Task<Result<HelpThread>> OnSupportAsync(long id, Func<HelpViewer, HelpRequestEntity, Task<Result<HelpRequestEntity>>> act, CancellationToken token)
    {
        var found = await AdministrationAsync(token);
        if (!found.IsSuccess) return Result<HelpThread>.Failure(found.Error);
        var viewer = found.Value;
        return await ToOperation(viewer).SingleOrDefaultAsync(item => item.Id == id, token) is { } request
            ? await SupportShownAsync(viewer, await act(viewer, request), token) : HelpRules.NotFound<HelpThread>();
    }

    private async Task<Result<HelpThread>> SupportShownAsync(HelpViewer viewer, Result<HelpRequestEntity> request, CancellationToken token) =>
        !request.IsSuccess ? Result<HelpThread>.Failure(request.Error)
            : Result<HelpThread>.Success(await rules.ThreadAsync(request.Value, new HelpReader(viewer.User, Asking: !viewer.Operation, CanAnswer: viewer.Operation, viewer.Operation, SeesTies: true), token));

    private async Task<Result<HelpRequestEntity>> ClosedAsync(HelpRequestEntity request, Guid by, CancellationToken token)
    {
        await rules.CloseAsync(request, by, token);
        return Result<HelpRequestEntity>.Success(request);
    }

    private async Task<Result<HelpViewer>> AnswererAsync(CancellationToken token)
    {
        var found = await rules.ViewerAsync(token);
        if (!found.IsSuccess) return found;
        return found.Value.Answers ? found : HelpRules.Forbidden<HelpViewer>("Só a administração da empresa responde aos pedidos de ajuda.");
    }

    private async Task<Result<HelpViewer>> AdministrationAsync(CancellationToken token)
    {
        var found = await rules.ViewerAsync(token);
        if (!found.IsSuccess) return found;
        return found.Value.Administers ? found : HelpRules.Forbidden<HelpViewer>("Quem pede suporte à SIPAT Online é o administrador da empresa.");
    }
}
