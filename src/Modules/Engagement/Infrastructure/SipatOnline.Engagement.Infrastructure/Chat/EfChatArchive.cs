using Microsoft.EntityFrameworkCore;
using SipatOnline.Engagement.Application.Chat.Platform;
using SipatOnline.Engagement.Domain.Chat;
using SipatOnline.Infrastructure.Persistence;
using SipatOnline.Infrastructure.Persistence.Engagement.Chat;
using SipatOnline.Infrastructure.Persistence.Identity;
using SipatOnline.Infrastructure.Persistence.Tenancy;

namespace SipatOnline.Engagement.Infrastructure.Chat;

/// <summary>
/// The messages of one company as the operation exports and releases them. The operation is outside any company, so
/// the global filter lets every company through: the company is always named.
/// </summary>
public sealed class EfChatArchive(PlatformDbContext db) : IChatArchive
{
    public async Task<ChatArchiveCompany?> CompanyAsync(Guid companyId, CancellationToken cancellationToken)
    {
        var company = await db.Tenants.AsNoTracking().Where(item => item.Id == companyId).Select(item => new { item.Name, item.Key }).SingleOrDefaultAsync(cancellationToken);
        if (company is null) return null;
        return new ChatArchiveCompany(company.Name, company.Key, await db.CompanyUnits.OfCompany(companyId).NamesAsync(cancellationToken));
    }

    public Task<int> CountAsync(ChatArchiveScope scope, CancellationToken cancellationToken) => Of(scope).CountAsync(cancellationToken);

    // what a serious report was keeping is now kept for the case too, so the end of the report does not let it go
    public Task PreserveAsync(ChatArchiveScope scope, string reason, DateTimeOffset now, CancellationToken cancellationToken) =>
        Of(scope).Where(item => item.PreservedAt == null || item.PreservedReason == ChatWords.SeriousReport)
            .ExecuteUpdateAsync(set => set.SetProperty(item => item.PreservedAt, item => item.PreservedAt ?? now).SetProperty(item => item.PreservedReason, reason), cancellationToken);

    public async Task<IReadOnlyList<ChatArchiveRow>> RowsAsync(ChatArchiveScope scope, CancellationToken cancellationToken) =>
        await Of(scope).AsNoTracking().OrderBy(item => item.Id)
            .Select(item => new ChatArchiveRow(item.Id, item.UnitId, item.AuthorId, item.FromOperation, item.Body, item.SentAt, item.RemovedAt, item.RemovedBy,
                item.RemovalReason, item.HiddenAt, item.PreservedAt)).ToListAsync(cancellationToken);

    public async Task<IReadOnlyDictionary<Guid, ChatArchivePerson>> PeopleAsync(IReadOnlyCollection<Guid> ids, CancellationToken cancellationToken) =>
        await db.Users.AsNoTracking().Where(user => ids.Contains(user.Id)).Select(user => new { user.Id, user.DisplayName, user.EmployeeIdentifier, user.TenantId })
            .ToDictionaryAsync(user => user.Id, user => new ChatArchivePerson(user.DisplayName, user.EmployeeIdentifier, user.TenantId), cancellationToken);

    public Task<int> ReleaseAsync(Guid companyId, DateTimeOffset since, DateTimeOffset until, CancellationToken cancellationToken) =>
        db.ChatMessages.OfCompany(companyId).Where(item => item.PreservedAt != null && item.SentAt >= since && item.SentAt < until)
            .ExecuteUpdateAsync(set => set.SetProperty(item => item.PreservedAt, (DateTimeOffset?)null).SetProperty(item => item.PreservedReason, (string?)null),
                cancellationToken);

    private IQueryable<ChatMessageEntity> Of(ChatArchiveScope scope) =>
        db.ChatMessages.OfCompany(scope.CompanyId).Where(item => item.SentAt >= scope.Since && item.SentAt < scope.Until && (scope.AllGroups || item.UnitId == scope.Unit));
}
