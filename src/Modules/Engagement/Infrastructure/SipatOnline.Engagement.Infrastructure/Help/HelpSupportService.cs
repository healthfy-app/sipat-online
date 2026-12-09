using SipatOnline.Engagement.Application.Help;
using SipatOnline.Infrastructure.Help;
using SipatOnline.Infrastructure;
using Microsoft.EntityFrameworkCore;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Engagement.Infrastructure.Help;

/// <summary>
/// The administration of a company asking the operation for support. What it asks is the company's, so anyone who
/// administers it reads it and goes on. The operation, inside the company, answers it instead of asking.
/// </summary>
public sealed class HelpSupportService(HelpRules rules, HelpReading reading, HelpFaqService faq, HelpDeskAccess access) : IHelpSupport
{
    public async Task<Result<HelpSupport>> ListAsync(string? view, int offset, CancellationToken token)
    {
        var found = await access.AdministrationAsync(token);
        if (!found.IsSuccess) return Result<HelpSupport>.Failure(found.Error);
        var viewer = found.Value;
        var asked = access.ToOperation(viewer).AsNoTracking();
        asked = view switch
        {
            "open" => asked.Where(item => item.Status != HelpStatus.Closed),
            "closed" => asked.Where(item => item.Status == HelpStatus.Closed),
            _ => asked
        };
        var rows = await reading.RowsAsync(HelpReading.Ordered(asked, null), offset, companies: false, token);
        return Result<HelpSupport>.Success(new HelpSupport(viewer.Operation, await faq.ForAsync(HelpAudience.Administration, token), rows.Items, rows.More));
    }

    /// <summary>Asks the operation, on its own or about what a person of the company asked.</summary>
    public async Task<Result<HelpThread>> AskAsync(HelpAsk ask, CancellationToken token)
    {
        var found = await access.AdministrationAsync(token);
        if (!found.IsSuccess) return Result<HelpThread>.Failure(found.Error);
        var viewer = found.Value;
        if (viewer.Operation) return HelpRules.Forbidden<HelpThread>("O suporte é pedido pela administração da empresa.");
        if (ask.OriginId is { } originId && !await access.OfPeople(viewer).AsNoTracking().AnyAsync(item => item.Id == originId, token)) return HelpRules.NotFound<HelpThread>();
        return await ShownAsync(viewer, await rules.OpenAsync(viewer, ask, toOperation: true, ask.OriginId, token), token);
    }

    public Task<Result<HelpThread>> GetAsync(long id, CancellationToken token) =>
        OnSupportAsync(id, (_, request) => Task.FromResult(Result<HelpRequestEntity>.Success(request)), token);

    public Task<Result<HelpThread>> WriteAsync(long id, string? text, CancellationToken token) =>
        OnSupportAsync(id, (viewer, request) => rules.AddAsync(request, viewer.User, viewer.Operation ? HelpSide.Operation : HelpSide.Requester, text, token), token);

    public Task<Result<HelpThread>> CloseAsync(long id, CancellationToken token) =>
        OnSupportAsync(id, (viewer, request) => access.ClosedAsync(request, viewer.User, token), token);

    public async Task<Result<bool>> ReadAsync(long id, long lastId, CancellationToken token)
    {
        var found = await access.AdministrationAsync(token);
        if (!found.IsSuccess) return Result<bool>.Failure(found.Error);
        var viewer = found.Value;
        if (await access.ToOperation(viewer).SingleOrDefaultAsync(item => item.Id == id, token) is not { } request) return HelpRules.NotFound<bool>();
        if (!viewer.Operation) await rules.ReadAsync(request, lastId, token);
        return Result<bool>.Success(true);
    }

    private async Task<Result<HelpThread>> OnSupportAsync(long id, Func<HelpViewer, HelpRequestEntity, Task<Result<HelpRequestEntity>>> act, CancellationToken token)
    {
        var found = await access.AdministrationAsync(token);
        if (!found.IsSuccess) return Result<HelpThread>.Failure(found.Error);
        var viewer = found.Value;
        return await access.ToOperation(viewer).SingleOrDefaultAsync(item => item.Id == id, token) is { } request
            ? await ShownAsync(viewer, await act(viewer, request), token) : HelpRules.NotFound<HelpThread>();
    }

    private async Task<Result<HelpThread>> ShownAsync(HelpViewer viewer, Result<HelpRequestEntity> request, CancellationToken token) =>
        !request.IsSuccess ? Result<HelpThread>.Failure(request.Error)
            : Result<HelpThread>.Success(await reading.ThreadAsync(request.Value, new HelpReader(viewer.User, Asking: !viewer.Operation, CanAnswer: viewer.Operation, viewer.Operation, SeesTies: true), token));
}
