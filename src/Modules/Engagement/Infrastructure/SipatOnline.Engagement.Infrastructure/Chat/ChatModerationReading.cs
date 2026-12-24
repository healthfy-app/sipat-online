using Microsoft.EntityFrameworkCore;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.Engagement.Application.Auditing;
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
    public Task<int> WaitingReportsAsync(ChatViewer viewer, CancellationToken cancellationToken) =>
        moderation.Of(viewer, db.ChatMessages.AsNoTracking())
            .SelectMany(message => db.ChatReports.Where(report => report.MessageId == message.Id && report.ResolvedAt == null)).CountAsync(cancellationToken);

    public async Task<IReadOnlyList<ChatReport>> ReportsAsync(ChatViewer viewer, CancellationToken cancellationToken)
    {
        var reported = await (from report in db.ChatReports.AsNoTracking()
                              join message in moderation.Of(viewer, db.ChatMessages.AsNoTracking()) on report.MessageId equals message.Id
                              where report.ResolvedAt == null
                              orderby report.CreatedAt
                              select new ReportedMessage(report.Id, report.Category, report.Reason, report.CreatedAt, message.Id, message.UnitId, message.AuthorId,
                                  message.FromOperation, message.Body, message.RemovedAt != null, message.HiddenAt != null))
            .Take(ChatLimits.ReportsShown).ToListAsync(cancellationToken);
        var authors = reported.Select(message => message.AuthorId).Distinct().ToArray();
        var moderated = await CompanyLevels.ModeratedAsync(db, viewer.Tenant, viewer.Reach, authors, cancellationToken);
        var names = await db.Users.Where(user => authors.Contains(user.Id)).NamesAsync(cancellationToken);
        // of the units, only the ones these messages were in
        var unitIds = reported.Select(message => message.UnitId).OfType<Guid>().Distinct().ToArray();
        var units = unitIds.Length == 0 ? [] : await db.CompanyUnits.Where(unit => unitIds.Contains(unit.Id)).NamesAsync(cancellationToken);
        return reported.Select(message => ChatReportView.Of(viewer, message, ChatGroupNames.Of(message.UnitId, units), names.GetValueOrDefault(message.AuthorId),
            moderated.Contains(message.AuthorId))).ToArray();
    }

    public async Task<IReadOnlyList<ChatMuted>> MutedAsync(ChatViewer viewer, CancellationToken cancellationToken) =>
        await (from mute in db.ChatMutes.AsNoTracking()
               join user in db.Users.AsNoTracking().Within(viewer.Reach.Narrow(PeopleScope.Everyone)) on mute.UserId equals user.Id
               orderby user.DisplayName
               select new ChatMuted(user.Id, user.DisplayName, mute.Reason, mute.MutedAt)).ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<ChatAuditLine>> AuditAsync(Guid tenant, CancellationToken cancellationToken)
    {
        var acts = await db.AuditEntries.AsNoTracking().OfCompany(tenant).Where(item => item.Action.StartsWith(ChatAuditActions.Prefix))
            .OrderByDescending(item => item.OccurredAt).Take(ChatLimits.AuditShown)
            .Select(item => new ChatAct(item.OccurredAt, item.Action, item.ActorId, item.SubjectId, item.SubjectType == AuditSubjects.Person)).ToListAsync(cancellationToken);
        var ids = acts.SelectMany(act => act.People).Distinct().ToArray();
        // an account of no company is of the operation
        var names = await db.Users.AsNoTracking().Where(user => ids.Contains(user.Id)).Select(user => new { user.Id, user.DisplayName, user.TenantId })
            .ToDictionaryAsync(user => user.Id, user => SpeakerNames.Of(user.DisplayName, operation: user.TenantId is null), cancellationToken);
        return acts.Select(act => ChatAuditView.Of(act, names)).ToArray();
    }
}
