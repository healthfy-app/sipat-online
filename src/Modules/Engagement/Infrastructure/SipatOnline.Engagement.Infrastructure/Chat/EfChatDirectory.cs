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
    public async Task<ChatMember?> MemberAsync(Guid user, Guid tenant, CancellationToken cancellationToken)
    {
        var found = await (from account in db.Users.AsNoTracking().Where(item => item.Id == user)
                           from company in db.Tenants.AsNoTracking().Where(item => item.Id == tenant).DefaultIfEmpty()
                           select new Row(account.TenantId, account.UnitId, account.DisplayName, account.IsActive, company != null,
                               company == null ? 0 : company.Plan, company != null && company.ChatEnabled, company != null && company.HelpDisabled,
                               company != null && company.IsActive, null, false, false)).SingleOrDefaultAsync(cancellationToken);
        return found?.Member();
    }

    public async Task<(ChatMember Member, ChatStanding Standing)?> SeatAsync(Guid user, Guid tenant, CancellationToken cancellationToken)
    {
        // the same reading as MemberAsync, with the picture, the notice and the silence: the chat's state asks for them all every minute
        var found = await (from account in db.Users.AsNoTracking().Where(item => item.Id == user)
                           from company in db.Tenants.AsNoTracking().Where(item => item.Id == tenant).DefaultIfEmpty()
                           select new Row(account.TenantId, account.UnitId, account.DisplayName, account.IsActive, company != null,
                               company == null ? 0 : company.Plan, company != null && company.ChatEnabled, company != null && company.HelpDisabled,
                               company != null && company.IsActive,
                               db.UserPictures.Where(picture => picture.UserId == account.Id).Select(picture => picture.Version).FirstOrDefault(),
                               db.ChatAcceptances.Any(acceptance => acceptance.UserId == account.Id && acceptance.Version >= ChatLimits.NoticeVersion),
                               db.ChatMutes.Any(mute => mute.UserId == account.Id))).SingleOrDefaultAsync(cancellationToken);
        if (found is null) return null;
        return (found.Member(), new ChatStanding(found.Picture is { } version ? UserPictureEntity.Link(user, version) : null, found.Accepted, found.Muted));
    }

    public async Task<string?> PictureAsync(Guid user, CancellationToken cancellationToken) =>
        await db.UserPictures.AsNoTracking().Where(item => item.UserId == user).Select(item => item.Version).SingleOrDefaultAsync(cancellationToken) is { } version
            ? UserPictureEntity.Link(user, version) : null;

    public Task<bool> OpenUnitAsync(Guid unit, CancellationToken cancellationToken) =>
        db.CompanyUnits.AsNoTracking().AnyAsync(item => item.Id == unit && item.IsActive && !item.ChatDisabled, cancellationToken);

    public Task<bool> MayModerateAsync(ChatViewer viewer, Guid user, CancellationToken cancellationToken) =>
        CompanyLevels.MayModerateAsync(db, viewer.Tenant, viewer.Reach, user, cancellationToken);

    /// <summary>The plan, as it is kept with the company, has the chat; an unknown plan has nothing.</summary>
    public static bool InPlan(int plan) => Enum.IsDefined(typeof(CompanyPlan), plan) && CompanyCapabilities.For((CompanyPlan)plan).Chat;

    private sealed record Row(Guid? TenantId, Guid? UnitId, string Name, bool IsActive, bool HasCompany, int Plan, bool ChatEnabled,
        bool HelpDisabled, bool CompanyActive, string? Picture, bool Accepted, bool Muted)
    {
        public ChatMember Member() => new(TenantId, UnitId, Name, IsActive,
            HasCompany ? new ChatCompany(CompanyActive, InPlan(Plan), ChatEnabled, HelpDisabled) : null);
    }
}
