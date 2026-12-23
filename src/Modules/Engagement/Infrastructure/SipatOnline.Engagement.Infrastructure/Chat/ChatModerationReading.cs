using Microsoft.EntityFrameworkCore;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.Engagement.Application.Chat;
using SipatOnline.Engagement.Domain.Chat;
using SipatOnline.Engagement.Domain.Text;
using SipatOnline.Infrastructure.Persistence;
using SipatOnline.Infrastructure.Persistence.Identity;
using SipatOnline.Infrastructure.Persistence.Tenancy;

namespace SipatOnline.Engagement.Infrastructure.Chat;

/// <summary>What the moderation reads: the reports waiting, who is silenced, and what was done. Of the company of the address only.</summary>
public sealed class ChatModerationReading(PlatformDbContext db, ChatModeration moderation)
{
    private const string Reporter = "Uma pessoa do grupo";

    public Task<int> WaitingReportsAsync(ChatViewer viewer, CancellationToken cancellationToken) =>
        moderation.Of(viewer, db.ChatMessages.AsNoTracking())
            .SelectMany(message => db.ChatReports.Where(report => report.MessageId == message.Id && report.ResolvedAt == null)).CountAsync(cancellationToken);

    public async Task<IReadOnlyList<ChatReport>> ReportsAsync(ChatViewer viewer, CancellationToken cancellationToken)
    {
        var rows = await (from report in db.ChatReports.AsNoTracking()
                          join message in moderation.Of(viewer, db.ChatMessages.AsNoTracking()) on report.MessageId equals message.Id
                          where report.ResolvedAt == null
                          orderby report.CreatedAt
                          select new { report, message }).Take(ChatLimits.ReportsShown).ToListAsync(cancellationToken);
        var people = rows.Select(row => row.message.AuthorId).Distinct().ToArray();
        var muteable = await CompanyLevels.ModeratedAsync(db, viewer.Tenant, viewer.Reach, people, cancellationToken);
        var names = await db.Users.Where(user => people.Contains(user.Id)).NamesAsync(cancellationToken);
        // of the units, only the ones these messages were in
        var unitIds = rows.Select(row => row.message.UnitId).OfType<Guid>().Distinct().ToArray();
        var units = unitIds.Length == 0 ? [] : await db.CompanyUnits.Where(unit => unitIds.Contains(unit.Id)).NamesAsync(cancellationToken);
        return rows.Select(row => new ChatReport(row.report.Id, row.message.Id,
            row.message.UnitId is { } unit ? units.GetValueOrDefault(unit, ChatGroups.UnitName) : ChatGroups.GeneralName,
            row.message.FromOperation ? SpeakerNames.Operation : names.GetValueOrDefault(row.message.AuthorId, SpeakerNames.Unknown), row.message.AuthorId, row.message.Body,
            row.report.Category, row.report.Reason, row.report.CreatedAt, row.message.RemovedAt is not null, row.message.HiddenAt is not null, row.message.AuthorId == viewer.User,
            row.message.AuthorId != viewer.User && !row.message.FromOperation && muteable.Contains(row.message.AuthorId))).ToArray();
    }

    public async Task<IReadOnlyList<ChatMuted>> MutedAsync(ChatViewer viewer, CancellationToken cancellationToken) =>
        await (from mute in db.ChatMutes.AsNoTracking()
               join user in db.Users.AsNoTracking().Within(viewer.Reach.Narrow(PeopleScope.Everyone)) on mute.UserId equals user.Id
               orderby user.DisplayName
               select new ChatMuted(user.Id, user.DisplayName, mute.Reason, mute.MutedAt)).ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<ChatAuditLine>> AuditAsync(Guid tenant, CancellationToken cancellationToken)
    {
        var rows = await db.AuditEntries.AsNoTracking().OfCompany(tenant).Where(item => item.Action.StartsWith("chat."))
            .OrderByDescending(item => item.OccurredAt).Take(ChatLimits.AuditShown).ToListAsync(cancellationToken);
        var ids = rows.Select(row => row.ActorId).Concat(rows.Where(row => row.SubjectType == "user").Select(row => row.SubjectId))
            .Select(value => Guid.TryParse(value, out var id) ? id : Guid.Empty).Where(id => id != Guid.Empty).Distinct().ToArray();
        var people = await db.Users.AsNoTracking().Where(user => ids.Contains(user.Id))
            .Select(user => new { user.Id, user.DisplayName, user.TenantId }).ToDictionaryAsync(user => user.Id, cancellationToken);
        string Name(string value) => Guid.TryParse(value, out var id) && people.TryGetValue(id, out var person)
            ? person.TenantId is null ? SpeakerNames.Operation : person.DisplayName : value;
        return rows.Select(row => new ChatAuditLine(row.OccurredAt, row.Action,
            // who reports is never named (Lei 14.457/2022, art. 23, II)
            row.Action == "chat.message.reported" ? Reporter : Name(row.ActorId),
            row.SubjectType == "user" ? Name(row.SubjectId) : row.SubjectId)).ToArray();
    }
}
