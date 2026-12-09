using SipatOnline.Infrastructure.Help;
using SipatOnline.Infrastructure;
using Microsoft.EntityFrameworkCore;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Engagement.Infrastructure.Help;

/// <summary>
/// Who may use the desk of a company, and which requests it sees: the requests of its people it answers, the support it asked
/// the operation. Shared by the desk and the support.
/// </summary>
public sealed class HelpDeskAccess(PlatformDbContext db, HelpRules rules)
{
    public IQueryable<HelpRequestEntity> OfPeople(HelpViewer viewer) => rules.ToAnswer(viewer.Tenant, viewer.Reach);

    public IQueryable<HelpRequestEntity> ToOperation(HelpViewer viewer) => db.HelpRequests.Where(item => item.TenantId == viewer.Tenant && item.ToOperation);

    public async Task<Result<HelpRequestEntity>> ClosedAsync(HelpRequestEntity request, Guid by, CancellationToken token)
    {
        await rules.CloseAsync(request, by, token);
        return Result<HelpRequestEntity>.Success(request);
    }

    public async Task<Result<HelpViewer>> AnswererAsync(CancellationToken token)
    {
        var found = await rules.ViewerAsync(token);
        if (!found.IsSuccess) return found;
        return found.Value.Answers ? found : HelpRules.Forbidden<HelpViewer>("Só a administração da empresa responde aos pedidos de ajuda.");
    }

    public async Task<Result<HelpViewer>> AdministrationAsync(CancellationToken token)
    {
        var found = await rules.ViewerAsync(token);
        if (!found.IsSuccess) return found;
        return found.Value.Administers ? found : HelpRules.Forbidden<HelpViewer>("Quem pede suporte à SIPAT Online é o administrador da empresa.");
    }
}
