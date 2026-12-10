using Microsoft.EntityFrameworkCore;
using SipatOnline.BuildingBlocks.Application.Plans;
using SipatOnline.Engagement.Application.Chat;
using SipatOnline.Engagement.Domain.Chat;
using SipatOnline.Infrastructure;
using SipatOnline.Infrastructure.Identity;
using SipatOnline.Infrastructure.Profile;

namespace SipatOnline.Engagement.Infrastructure.Chat;

/// <summary>The accounts, companies and groups as the chat reads them. The units are of the company of the address (the global filter).</summary>
public sealed class EfChatDirectory(PlatformDbContext db) : IChatDirectory
{
    public async Task<ChatMember?> MemberAsync(Guid user, CancellationToken cancellationToken) =>
        await db.Users.AsNoTracking().Where(item => item.Id == user)
            .Select(item => new ChatMember(item.TenantId, item.UnitId, item.DisplayName, item.IsActive)).SingleOrDefaultAsync(cancellationToken);

    public async Task<ChatCompany?> CompanyAsync(Guid tenant, CancellationToken cancellationToken)
    {
        var company = await db.Tenants.AsNoTracking().Where(item => item.Id == tenant)
            .Select(item => new { item.Plan, item.ChatEnabled, item.HelpDisabled, item.IsActive }).SingleOrDefaultAsync(cancellationToken);
        return company is null ? null : new ChatCompany(company.IsActive, InPlan(company.Plan), company.ChatEnabled, company.HelpDisabled);
    }

    public async Task<string?> PictureAsync(Guid user, CancellationToken cancellationToken) =>
        await db.UserPictures.AsNoTracking().Where(item => item.UserId == user).Select(item => item.Version).SingleOrDefaultAsync(cancellationToken) is { } version
            ? UserPictureEntity.Link(user, version) : null;

    public async Task<IReadOnlyList<(Guid? Unit, string Name)>> GroupsAsync(ChatViewer viewer, CancellationToken cancellationToken)
    {
        // a participant is in their own unit's; a coordinator also in the ones they coordinate; who administers, in all of them
        var every = viewer.Reach.WholeCompany;
        var reached = viewer.Reach.Units?.ToArray() ?? [];
        var units = await db.CompanyUnits.AsNoTracking()
            .Where(unit => unit.IsActive && !unit.ChatDisabled && (every || unit.Id == viewer.UnitId || reached.Contains(unit.Id)))
            .OrderBy(unit => unit.Name).Select(unit => new { unit.Id, unit.Name }).ToListAsync(cancellationToken);
        return [(null, ChatGroups.GeneralName), .. units.Select(unit => ((Guid?)unit.Id, unit.Name))];
    }

    public Task<bool> OpenUnitAsync(Guid unit, CancellationToken cancellationToken) =>
        db.CompanyUnits.AsNoTracking().AnyAsync(item => item.Id == unit && item.IsActive && !item.ChatDisabled, cancellationToken);

    public Task<bool> MayModerateAsync(ChatViewer viewer, Guid user, CancellationToken cancellationToken) =>
        CompanyLevels.MayModerateAsync(db, viewer.Tenant, viewer.Reach, user, cancellationToken);

    /// <summary>The plan, as it is kept with the company, has the chat; an unknown plan has nothing.</summary>
    public static bool InPlan(int plan) => Enum.IsDefined(typeof(CompanyPlan), plan) && CompanyCapabilities.For((CompanyPlan)plan).Chat;
}
