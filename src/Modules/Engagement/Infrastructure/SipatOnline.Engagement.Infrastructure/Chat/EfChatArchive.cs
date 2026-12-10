using Microsoft.EntityFrameworkCore;
using SipatOnline.Engagement.Application.Chat.Platform;
using SipatOnline.Infrastructure;
using SipatOnline.Infrastructure.Chat;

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
        var units = await db.CompanyUnits.AsNoTracking().Where(item => item.TenantId == companyId).ToDictionaryAsync(item => item.Id, item => item.Name, cancellationToken);
        return new ChatArchiveCompany(company.Name, company.Key, units);
    }

    public Task<int> CountAsync(ChatArchiveScope scope, CancellationToken cancellationToken) => Of(scope).CountAsync(cancellationToken);

    public Task PreserveAsync(ChatArchiveScope scope, string reason, DateTimeOffset now, CancellationToken cancellationToken) =>
        Of(scope).Where(item => item.PreservedAt == null)
            .ExecuteUpdateAsync(set => set.SetProperty(item => item.PreservedAt, now).SetProperty(item => item.PreservedReason, reason), cancellationToken);

    public async Task<IReadOnlyList<ChatArchiveRow>> RowsAsync(ChatArchiveScope scope, CancellationToken cancellationToken) =>
        await Of(scope).AsNoTracking().OrderBy(item => item.Id)
            .Select(item => new ChatArchiveRow(item.Id, item.UnitId, item.AuthorId, item.FromOperation, item.Body, item.SentAt, item.RemovedAt, item.RemovedBy,
                item.RemovalReason, item.HiddenAt, item.PreservedAt)).ToListAsync(cancellationToken);

    public async Task<IReadOnlyDictionary<Guid, ChatArchivePerson>> PeopleAsync(IReadOnlyCollection<Guid> ids, CancellationToken cancellationToken) =>
        await db.Users.AsNoTracking().Where(user => ids.Contains(user.Id))
            .ToDictionaryAsync(user => user.Id, user => new ChatArchivePerson(user.DisplayName, user.EmployeeIdentifier, user.TenantId), cancellationToken);

    public Task<int> ReleaseAsync(Guid companyId, DateTimeOffset since, DateTimeOffset until, CancellationToken cancellationToken) =>
        db.ChatMessages.Where(item => item.TenantId == companyId && item.PreservedAt != null && item.SentAt >= since && item.SentAt < until)
            .ExecuteUpdateAsync(set => set.SetProperty(item => item.PreservedAt, (DateTimeOffset?)null).SetProperty(item => item.PreservedReason, (string?)null),
                cancellationToken);

    public Task SaveAsync(CancellationToken cancellationToken) => db.SaveChangesAsync(cancellationToken);

    private IQueryable<ChatMessageEntity> Of(ChatArchiveScope scope) =>
        db.ChatMessages.Where(item => item.TenantId == scope.CompanyId && item.SentAt >= scope.Since && item.SentAt < scope.Until && (scope.AllGroups || item.UnitId == scope.Unit));
}
