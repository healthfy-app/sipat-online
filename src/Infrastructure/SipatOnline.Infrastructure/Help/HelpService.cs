using Microsoft.EntityFrameworkCore;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Infrastructure.Help;

/// <summary>A person's own page of help: the questions that may already answer them, and what they asked.</summary>
public sealed record HelpHome(IReadOnlyList<HelpArticle> Faq, IReadOnlyList<HelpRow> Requests);

/// <summary>
/// The side of who asks: a participant, or the supervision, asks the administration of their own company. A person
/// reaches only their own requests. The administration does not ask itself; it answers (see <see cref="HelpDeskService"/>).
/// </summary>
public sealed class HelpService(PlatformDbContext db, HelpRules rules, HelpFaqService faq)
{
    private const int ListSize = 50;

    public async Task<Result<HelpHome>> HomeAsync(CancellationToken token)
    {
        var found = await PersonAsync(token);
        if (!found.IsSuccess) return Result<HelpHome>.Failure(found.Error);
        var mine = await Mine(found.Value).AsNoTracking().OrderByDescending(item => item.LastMessageAt).Take(ListSize).ToListAsync(token);
        var ids = mine.Select(item => item.Id).ToArray();
        var rows = await rules.RowsAsync(db.HelpRequests.AsNoTracking().Where(item => ids.Contains(item.Id)).OrderByDescending(item => item.LastMessageAt), 0, companies: false, token);
        return Result<HelpHome>.Success(new HelpHome(await faq.ForAsync(HelpAudience.Participants, token), rows.Items));
    }

    public async Task<Result<HelpThread>> OpenAsync(HelpAsk ask, CancellationToken token)
    {
        var found = await PersonAsync(token);
        if (!found.IsSuccess) return Result<HelpThread>.Failure(found.Error);
        return await ShownAsync(found.Value, await rules.OpenAsync(found.Value, ask, toOperation: false, null, token), token);
    }

    public async Task<Result<HelpThread>> GetAsync(long id, CancellationToken token)
    {
        var (viewer, request) = await FindAsync(id, token);
        return viewer is null ? Result<HelpThread>.Failure(request.Error) : await ShownAsync(viewer, request, token);
    }

    public async Task<Result<HelpThread>> WriteAsync(long id, string? text, CancellationToken token)
    {
        var (viewer, request) = await FindAsync(id, token);
        if (viewer is null || !request.IsSuccess) return Result<HelpThread>.Failure(request.Error);
        return await ShownAsync(viewer, await rules.AddAsync(request.Value, viewer.User, HelpSide.Requester, text, token), token);
    }

    public async Task<Result<bool>> ReadAsync(long id, long lastId, CancellationToken token)
    {
        var (_, request) = await FindAsync(id, token);
        if (!request.IsSuccess) return Result<bool>.Failure(request.Error);
        await rules.ReadAsync(request.Value, lastId, token);
        return Result<bool>.Success(true);
    }

    public async Task<Result<HelpThread>> CloseAsync(long id, CancellationToken token)
    {
        var (viewer, request) = await FindAsync(id, token);
        if (viewer is null || !request.IsSuccess) return Result<HelpThread>.Failure(request.Error);
        await rules.CloseAsync(request.Value, viewer.User, token);
        return await ShownAsync(viewer, request, token);
    }

    private IQueryable<HelpRequestEntity> Mine(HelpViewer viewer) =>
        db.HelpRequests.Where(item => item.RequesterId == viewer.User && !item.ToOperation && item.TenantId == viewer.Tenant);

    private async Task<(HelpViewer? Viewer, Result<HelpRequestEntity> Request)> FindAsync(long id, CancellationToken token)
    {
        var found = await PersonAsync(token);
        if (!found.IsSuccess) return (null, Result<HelpRequestEntity>.Failure(found.Error));
        return (found.Value, await Mine(found.Value).SingleOrDefaultAsync(item => item.Id == id, token) is { } request
            ? Result<HelpRequestEntity>.Success(request) : HelpRules.NotFound<HelpRequestEntity>());
    }

    private async Task<Result<HelpThread>> ShownAsync(HelpViewer viewer, Result<HelpRequestEntity> request, CancellationToken token) =>
        !request.IsSuccess ? Result<HelpThread>.Failure(request.Error)
            : Result<HelpThread>.Success(await rules.ThreadAsync(request.Value, new HelpReader(viewer.User, Asking: true, CanAnswer: false, Operation: false, SeesTies: false), token));

    private async Task<Result<HelpViewer>> PersonAsync(CancellationToken token)
    {
        var found = await rules.ViewerAsync(token);
        if (!found.IsSuccess) return found;
        if (found.Value.Administers) return HelpRules.Forbidden<HelpViewer>("A administração responde aos pedidos, e pede suporte à SIPAT Online.");
        return found.Value.Enabled ? found
            : HelpRules.Failure<HelpViewer>("help.unavailable", "Os pedidos de ajuda estão desligados na sua empresa. Fale com a administração.");
    }
}
