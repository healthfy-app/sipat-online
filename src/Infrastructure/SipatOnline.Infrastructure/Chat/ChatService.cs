using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Infrastructure.Help;
using SipatOnline.Infrastructure.Identity;
using SipatOnline.Infrastructure.Profile;
using SipatOnline.Infrastructure.Tenancy;

namespace SipatOnline.Infrastructure.Chat;

/// <summary>A group of the chat: "geral" (the whole company) or a unit's id.</summary>
public sealed record ChatGroup(string Id, string Name, int Unread, long LastId);

/// <summary>
/// What the chat is for the person asking: whether its groups are on, what they still have to do, and their groups. The
/// help is there in every company, whether the groups are on or not. <paramref name="Audits"/>: reads what was done in the
/// chat of the whole company, which a coordinator does not.
/// </summary>
public sealed record ChatState(bool Available, bool Accepted, bool Muted, bool Moderates, bool Operation, Guid Me, string MyName,
    string? MyPicture, int NoticeVersion, int Reports, IReadOnlyList<ChatGroup> Groups, ChatHelp Help, bool Audits = false);

/// <summary>
/// <paramref name="Body"/> is null for a removed message, except for who moderates it. <paramref name="MayModerate"/> and
/// <paramref name="MayMute"/>: what whoever reads may do about it, and about who wrote it.
/// </summary>
public sealed record ChatMessage(long Id, Guid AuthorId, string Author, string? Picture, bool Mine, bool FromOperation, string? Body,
    DateTimeOffset SentAt, bool Removed, bool MayModerate = false, bool MayMute = false);

/// <summary><paramref name="Removed"/>: the messages of the group removed in the last minutes, for an open chat to hide them.</summary>
public sealed record ChatPage(IReadOnlyList<ChatMessage> Messages, IReadOnlyList<long> Removed, bool More);

public sealed record ChatReport(Guid Id, long MessageId, string Group, string Author, Guid AuthorId, string Body, string Category, string? Reason,
    DateTimeOffset CreatedAt, bool Removed, bool Hidden, bool Mine, bool MayMute);

public sealed record ChatMuted(Guid UserId, string Name, string? Reason, DateTimeOffset MutedAt);

public sealed record ChatAuditLine(DateTimeOffset At, string Action, string Actor, string Subject);

/// <summary>
/// The chat of one company: a general group and one per unit, text only. A participant is in the general group and in
/// their unit's; the company's administrators and the operation are in all of them and moderate. A coordinator is also in
/// the groups of their units, and moderates them and, in the general one, what the people of their units wrote. The chat
/// exists when the plan has it and the operation turned it on. Every act of moderation goes to the audit trail.
/// </summary>
public sealed class ChatService(PlatformDbContext db, ITenantContext tenantContext, ICurrentActor actor, ICompanyReach companyReach, IAuditTrail audit,
    ChatPulse pulse, HelpRules help, IMemoryCache cache, TimeProvider clock)
{
    /// <summary>The notice a person confirms before using the chat; raise it when its text changes.</summary>
    public const int NoticeVersion = 2;
    public const int MaximumLength = 2000;
    public const string General = "geral";
    public const string OperationName = "Equipe SIPAT Online";
    private const int PageSize = 50;
    private static readonly TimeSpan RemovedShownFor = TimeSpan.FromMinutes(5);

    private sealed record Viewer(Guid Tenant, Guid User, string Name, Guid? UnitId, bool Operation, CompanyReach Reach, bool Available, bool HelpEnabled)
    {
        /// <summary>Moderates something of the chat.</summary>
        public bool Moderates => Reach.Manages;
    }

    private sealed record Unit(Guid Id, string Name);

    public async Task<Result<ChatState>> StateAsync(CancellationToken token)
    {
        var found = await ViewerAsync(token);
        if (!found.IsSuccess) return Result<ChatState>.Failure(found.Error);
        var viewer = found.Value;
        var picture = await PictureOfAsync(viewer.User, token);
        var channel = await help.ChannelAsync(viewer.Tenant, viewer.User, viewer.Operation, viewer.Reach, viewer.HelpEnabled, token);
        if (!viewer.Available)
            return Result<ChatState>.Success(new ChatState(false, false, false, viewer.Moderates, viewer.Operation, viewer.User, viewer.Name,
                picture, NoticeVersion, 0, [], channel, viewer.Reach.WholeCompany));

        var accepted = viewer.Operation || await db.ChatAcceptances.AsNoTracking()
            .AnyAsync(item => item.UserId == viewer.User && item.Version >= NoticeVersion, token);
        var muted = !viewer.Operation && await db.ChatMutes.AsNoTracking()
            .AnyAsync(item => item.TenantId == viewer.Tenant && item.UserId == viewer.User, token);
        var reads = await db.ChatReads.AsNoTracking().Where(item => item.UserId == viewer.User && item.TenantId == viewer.Tenant)
            .ToDictionaryAsync(item => item.GroupId, item => item.LastReadId, token);
        var groups = new List<ChatGroup>();
        foreach (var (unit, name) in await GroupsAsync(viewer, token))
        {
            var key = unit ?? Guid.Empty;
            var last = await LastAsync(viewer.Tenant, unit, token);
            var read = reads.GetValueOrDefault(key);
            var unread = last <= read ? 0 : await db.ChatMessages.AsNoTracking().CountAsync(item => item.TenantId == viewer.Tenant &&
                item.UnitId == unit && item.Id > read && item.RemovedAt == null && item.HiddenAt == null && item.AuthorId != viewer.User, token);
            groups.Add(new ChatGroup(unit?.ToString("D") ?? General, name, unread, last));
        }

        var reports = viewer.Moderates
            ? await Moderated(viewer, db.ChatMessages.AsNoTracking())
                .SelectMany(message => db.ChatReports.Where(report => report.MessageId == message.Id && report.TenantId == viewer.Tenant && report.ResolvedAt == null)).CountAsync(token) : 0;
        return Result<ChatState>.Success(new ChatState(true, accepted, muted, viewer.Moderates, viewer.Operation, viewer.User, viewer.Name,
            picture, NoticeVersion, reports, groups, channel, viewer.Reach.WholeCompany));
    }

    public async Task<Result<bool>> AcceptAsync(CancellationToken token)
    {
        var found = await OpenViewerAsync(token);
        if (!found.IsSuccess) return Result<bool>.Failure(found.Error);
        var viewer = found.Value;
        var row = await db.ChatAcceptances.SingleOrDefaultAsync(item => item.UserId == viewer.User, token);
        if (row is null) db.ChatAcceptances.Add(row = new ChatAcceptanceEntity { UserId = viewer.User, TenantId = viewer.Tenant });
        if (row.Version < NoticeVersion)
        {
            row.Version = NoticeVersion;
            row.AcceptedAt = clock.GetUtcNow();
            await WriteAsync(viewer, "chat.notice.accepted", "user", viewer.User.ToString("D"), token);
            await db.SaveChangesAsync(token);
        }

        return Result<bool>.Success(true);
    }

    /// <summary>With <paramref name="after"/>: what came since. Otherwise the last page, or the one before <paramref name="before"/>.</summary>
    public async Task<Result<ChatPage>> MessagesAsync(string? group, long? after, long? before, CancellationToken token)
    {
        var found = await OpenViewerAsync(token);
        if (!found.IsSuccess) return Result<ChatPage>.Failure(found.Error);
        var viewer = found.Value;
        var place = await GroupAsync(viewer, group, token);
        if (!place.IsSuccess) return Result<ChatPage>.Failure(place.Error);
        var unit = place.Value.Unit;

        // the operation inside a company's group is a visit: it is written down, once an hour per group
        if (viewer.Operation && after is null && before is null &&
            cache.Get($"chat-visit:{viewer.User:N}:{viewer.Tenant:N}:{unit:N}") is null)
        {
            cache.Set($"chat-visit:{viewer.User:N}:{viewer.Tenant:N}:{unit:N}", true, TimeSpan.FromHours(1));
            await WriteAsync(viewer, "chat.group.opened_by_operation", "chat-group", unit?.ToString("D") ?? General, token);
            await db.SaveChangesAsync(token);
        }

        var all = db.ChatMessages.AsNoTracking().Where(item => item.TenantId == viewer.Tenant && item.UnitId == unit);
        List<ChatMessageEntity> rows;
        var more = false;
        if (after is { } since)
        {
            rows = await all.Where(item => item.Id > since).OrderBy(item => item.Id).Take(PageSize * 2).ToListAsync(token);
        }
        else
        {
            rows = await all.Where(item => before == null || item.Id < before).OrderByDescending(item => item.Id).Take(PageSize + 1).ToListAsync(token);
            more = rows.Count > PageSize;
            rows = rows.Take(PageSize).Reverse().ToList();
        }

        var authors = rows.Where(item => !item.FromOperation).Select(item => item.AuthorId).Distinct().ToArray();
        var names = await db.Users.AsNoTracking().Where(user => authors.Contains(user.Id))
            .ToDictionaryAsync(user => user.Id, user => user.DisplayName, token);
        var pictures = await db.UserPictures.AsNoTracking().Where(picture => authors.Contains(picture.UserId))
            .ToDictionaryAsync(picture => picture.UserId, picture => picture.Version, token);
        var removedSince = clock.GetUtcNow() - RemovedShownFor;
        var removed = after is null ? []
            : await all.Where(item => item.RemovedAt > removedSince || item.HiddenAt > removedSince).Select(item => item.Id).ToListAsync(token);

        // what was removed is read only by who moderates it
        var rowIds = rows.Select(item => item.Id).ToArray();
        var moderated = !viewer.Moderates || rowIds.Length == 0 ? []
            : (await Moderated(viewer, db.ChatMessages.AsNoTracking()).Where(item => rowIds.Contains(item.Id)).Select(item => item.Id).ToListAsync(token)).ToHashSet();
        var muteable = await CompanyLevels.ModeratedAsync(db, viewer.Tenant, viewer.Reach, viewer.Moderates ? authors : [], token);
        var messages = rows.Select(item => new ChatMessage(item.Id, item.AuthorId,
            item.FromOperation ? OperationName : names.GetValueOrDefault(item.AuthorId, "Colaborador"),
            item.FromOperation || !pictures.TryGetValue(item.AuthorId, out var version) ? null : UserPictureEntity.Link(item.AuthorId, version),
            item.AuthorId == viewer.User, item.FromOperation,
            (item.RemovedAt is null && item.HiddenAt is null) || moderated.Contains(item.Id) ? item.Body : null, item.SentAt, item.RemovedAt is not null || item.HiddenAt is not null,
            moderated.Contains(item.Id), item.AuthorId != viewer.User && !item.FromOperation && muteable.Contains(item.AuthorId))).ToArray();
        return Result<ChatPage>.Success(new ChatPage(messages, removed, more));
    }

    public async Task<Result<ChatMessage>> SendAsync(string? group, string? text, CancellationToken token)
    {
        var found = await OpenViewerAsync(token);
        if (!found.IsSuccess) return Result<ChatMessage>.Failure(found.Error);
        var viewer = found.Value;
        var place = await GroupAsync(viewer, group, token);
        if (!place.IsSuccess) return Result<ChatMessage>.Failure(place.Error);

        if (text is { Length: > MaximumLength * 2 }) return Failure<ChatMessage>("chat.message.too_long", $"A mensagem pode ter até {MaximumLength} caracteres.");
        var body = ChatTextGuard.Clean(text);
        if (body.Length == 0) return Failure<ChatMessage>("chat.message.empty", "Escreva a mensagem antes de enviar.");
        if (body.Length > MaximumLength) return Failure<ChatMessage>("chat.message.too_long", $"A mensagem pode ter até {MaximumLength} caracteres.");
        if (!viewer.Operation)
        {
            if (!await db.ChatAcceptances.AsNoTracking().AnyAsync(item => item.UserId == viewer.User && item.Version >= NoticeVersion, token))
                return Failure<ChatMessage>("chat.notice.required", "Leia e confirme o aviso do chat antes de escrever.");
            if (await db.ChatMutes.AsNoTracking().AnyAsync(item => item.TenantId == viewer.Tenant && item.UserId == viewer.User, token))
                return Failure<ChatMessage>("chat.muted", "Você pode ler o chat, mas não pode escrever nele. Fale com a administração da sua empresa.");
        }

        if (!pulse.MayWrite(viewer.User))
            return Failure<ChatMessage>("chat.too_fast", "Muitas mensagens em pouco tempo. Espere um instante e envie de novo.");
        if (ChatTextGuard.Refusal(body) is { } refusal)
        {
            await WriteAsync(viewer, "chat.message.refused", "user", viewer.User.ToString("D"), token);
            await db.SaveChangesAsync(token);
            return Failure<ChatMessage>("chat.message.unsafe", refusal);
        }

        if (ChatWordFilter.Find(body, await pulse.WordsAsync(db, token)) is not null)
        {
            // the attempt is written down; what was typed is not
            await WriteAsync(viewer, "chat.message.blocked", "user", viewer.User.ToString("D"), token);
            await db.SaveChangesAsync(token);
            return Failure<ChatMessage>("chat.word.blocked", "A mensagem tem uma palavra que não é permitida no chat. Reescreva e envie de novo.");
        }

        var row = new ChatMessageEntity
        {
            TenantId = viewer.Tenant,
            UnitId = place.Value.Unit,
            AuthorId = viewer.User,
            FromOperation = viewer.Operation,
            Body = body,
            SentAt = clock.GetUtcNow()
        };
        db.ChatMessages.Add(row);
        await db.SaveChangesAsync(token);
        pulse.Wrote(viewer.Tenant, row.UnitId ?? Guid.Empty, row.Id);
        await MarkAsync(viewer, row.UnitId, row.Id, token);
        var picture = viewer.Operation ? null : await PictureOfAsync(viewer.User, token);
        return Result<ChatMessage>.Success(new ChatMessage(row.Id, row.AuthorId, viewer.Operation ? OperationName : viewer.Name, picture, true,
            row.FromOperation, row.Body, row.SentAt, false,
            viewer.Moderates && await Moderated(viewer, db.ChatMessages.AsNoTracking()).AnyAsync(item => item.Id == row.Id, token)));
    }

    public async Task<Result<bool>> ReadAsync(string? group, long lastId, CancellationToken token)
    {
        var found = await OpenViewerAsync(token);
        if (!found.IsSuccess) return Result<bool>.Failure(found.Error);
        var place = await GroupAsync(found.Value, group, token);
        if (!place.IsSuccess) return Result<bool>.Failure(place.Error);
        await MarkAsync(found.Value, place.Value.Unit, lastId, token);
        return Result<bool>.Success(true);
    }

    /// <summary>The author takes their own message back; who moderates removes anyone's, with a reason.</summary>
    public async Task<Result<bool>> RemoveAsync(long messageId, string? reason, CancellationToken token)
    {
        var found = await OpenViewerAsync(token);
        if (!found.IsSuccess) return Result<bool>.Failure(found.Error);
        var viewer = found.Value;
        var message = await db.ChatMessages.SingleOrDefaultAsync(item => item.Id == messageId && item.TenantId == viewer.Tenant, token);
        if (message is null || !await SeesAsync(viewer, message.UnitId, token)) return Failure<bool>("chat.not_found", "A mensagem não foi encontrada.");
        if (message.AuthorId != viewer.User && !await Moderated(viewer, db.ChatMessages.AsNoTracking()).AnyAsync(item => item.Id == messageId, token))
            return Failure<bool>("chat.forbidden", "Só quem escreveu ou a moderação remove a mensagem.");
        if (message.RemovedAt is not null) return Result<bool>.Success(true);

        var now = clock.GetUtcNow();
        message.RemovedAt = now;
        message.RemovedBy = viewer.User;
        message.RemovalReason = Short(reason, 200);
        // someone who takes back their own message does not end what was reported about it
        foreach (var report in message.AuthorId == viewer.User ? []
            : await db.ChatReports.Where(item => item.MessageId == messageId && item.ResolvedAt == null).ToListAsync(token))
        {
            report.ResolvedAt = now;
            report.ResolvedBy = viewer.User;
        }

        await WriteAsync(viewer, message.AuthorId == viewer.User ? "chat.message.removed_by_author" : "chat.message.removed", "chat-message",
            messageId.ToString(System.Globalization.CultureInfo.InvariantCulture), token);
        await db.SaveChangesAsync(token);
        return Result<bool>.Success(true);
    }

    public async Task<Result<bool>> ReportAsync(long messageId, string? reason, string? about, CancellationToken token)
    {
        var found = await OpenViewerAsync(token);
        if (!found.IsSuccess) return Result<bool>.Failure(found.Error);
        var viewer = found.Value;
        var message = await db.ChatMessages.SingleOrDefaultAsync(item => item.Id == messageId && item.TenantId == viewer.Tenant, token);
        if (message is null || message.RemovedAt is not null || !await SeesAsync(viewer, message.UnitId, token))
            return Failure<bool>("chat.not_found", "A mensagem não foi encontrada.");
        if (await db.ChatReports.AnyAsync(item => item.MessageId == messageId && item.ReporterId == viewer.User, token))
            return Result<bool>.Success(true);

        var category = ChatReportCategory.Of(about);
        if (ChatReportCategory.IsSerious(category))
        {
            var now = clock.GetUtcNow();
            // what the moderation already looked at and kept is not hidden again by another report
            if (!await db.ChatReports.AnyAsync(item => item.MessageId == messageId && item.ResolvedAt != null, token)) message.HiddenAt ??= now;
            message.PreservedAt ??= now;
            message.PreservedReason ??= "Denúncia grave em análise";
        }

        db.ChatReports.Add(new ChatReportEntity
        {
            Id = Guid.NewGuid(),
            TenantId = viewer.Tenant,
            MessageId = messageId,
            ReporterId = viewer.User,
            Category = category,
            Reason = Short(reason, 300),
            CreatedAt = clock.GetUtcNow()
        });
        await WriteAsync(viewer, "chat.message.reported", "chat-message", messageId.ToString(System.Globalization.CultureInfo.InvariantCulture), token);
        await db.SaveChangesAsync(token);
        return Result<bool>.Success(true);
    }

    public async Task<Result<IReadOnlyList<ChatReport>>> ReportsAsync(CancellationToken token)
    {
        var found = await ModeratorAsync(token);
        if (!found.IsSuccess) return Result<IReadOnlyList<ChatReport>>.Failure(found.Error);
        var viewer = found.Value;
        var rows = await (from report in db.ChatReports.AsNoTracking()
                          join message in Moderated(viewer, db.ChatMessages.AsNoTracking()) on report.MessageId equals message.Id
                          where report.TenantId == viewer.Tenant && report.ResolvedAt == null
                          orderby report.CreatedAt
                          select new { report, message }).Take(200).ToListAsync(token);
        var people = rows.Select(row => row.message.AuthorId).Distinct().ToArray();
        var muteable = await CompanyLevels.ModeratedAsync(db, viewer.Tenant, viewer.Reach, people, token);
        var names = await db.Users.AsNoTracking().Where(user => people.Contains(user.Id)).ToDictionaryAsync(user => user.Id, user => user.DisplayName, token);
        var units = await db.CompanyUnits.AsNoTracking().Where(unit => unit.TenantId == viewer.Tenant).ToDictionaryAsync(unit => unit.Id, unit => unit.Name, token);
        return Result<IReadOnlyList<ChatReport>>.Success(rows.Select(row => new ChatReport(row.report.Id, row.message.Id,
            row.message.UnitId is { } unit ? units.GetValueOrDefault(unit, "Unidade") : "Geral",
            row.message.FromOperation ? OperationName : names.GetValueOrDefault(row.message.AuthorId, "Colaborador"), row.message.AuthorId, row.message.Body,
            row.report.Category, row.report.Reason, row.report.CreatedAt, row.message.RemovedAt is not null, row.message.HiddenAt is not null, row.message.AuthorId == viewer.User,
            row.message.AuthorId != viewer.User && !row.message.FromOperation && muteable.Contains(row.message.AuthorId))).ToArray());
    }

    /// <summary>The moderation looked at a report and left the message where it is.</summary>
    public async Task<Result<bool>> DismissReportAsync(Guid reportId, CancellationToken token)
    {
        var found = await ModeratorAsync(token);
        if (!found.IsSuccess) return Result<bool>.Failure(found.Error);
        var viewer = found.Value;
        var report = await db.ChatReports.SingleOrDefaultAsync(item => item.Id == reportId && item.TenantId == viewer.Tenant, token);
        var message = report is null ? null : await Moderated(viewer, db.ChatMessages).SingleOrDefaultAsync(item => item.Id == report.MessageId, token);
        if (report is null || message is null) return Failure<bool>("chat.not_found", "A denúncia não foi encontrada.");
        if (message.AuthorId == viewer.User)
            return Failure<bool>("chat.forbidden", "A denúncia é sobre uma mensagem sua: outra pessoa da moderação ou a operação decide.");
        if (report.ResolvedAt is null)
        {
            if (!await db.ChatReports.AnyAsync(item => item.MessageId == message.Id && item.Id != reportId && item.ResolvedAt == null, token)) message.HiddenAt = null;
            report.ResolvedAt = clock.GetUtcNow();
            report.ResolvedBy = viewer.User;
            await WriteAsync(viewer, "chat.report.dismissed", "chat-message", report.MessageId.ToString(System.Globalization.CultureInfo.InvariantCulture), token);
            await db.SaveChangesAsync(token);
        }

        return Result<bool>.Success(true);
    }

    public async Task<Result<IReadOnlyList<ChatMuted>>> MutedAsync(CancellationToken token)
    {
        var found = await ModeratorAsync(token);
        if (!found.IsSuccess) return Result<IReadOnlyList<ChatMuted>>.Failure(found.Error);
        var tenant = found.Value.Tenant;
        var reached = found.Value.Reach.Narrow(PeopleScope.Everyone);
        var rows = await (from mute in db.ChatMutes.AsNoTracking()
                          join user in db.Users.AsNoTracking().Within(reached) on mute.UserId equals user.Id
                          where mute.TenantId == tenant
                          orderby user.DisplayName
                          select new ChatMuted(user.Id, user.DisplayName, mute.Reason, mute.MutedAt)).ToListAsync(token);
        return Result<IReadOnlyList<ChatMuted>>.Success(rows);
    }

    public async Task<Result<bool>> MuteAsync(Guid userId, bool muted, string? reason, CancellationToken token)
    {
        var found = await ModeratorAsync(token);
        if (!found.IsSuccess) return Result<bool>.Failure(found.Error);
        var viewer = found.Value;
        if (!await CompanyLevels.MayModerateAsync(db, viewer.Tenant, viewer.Reach, userId, token))
            return Failure<bool>("chat.not_found", "A pessoa não foi encontrada nesta empresa.");
        var row = await db.ChatMutes.SingleOrDefaultAsync(item => item.TenantId == viewer.Tenant && item.UserId == userId, token);
        if (muted == (row is not null)) return Result<bool>.Success(true);
        if (muted)
            db.ChatMutes.Add(new ChatMuteEntity { TenantId = viewer.Tenant, UserId = userId, MutedBy = viewer.User, MutedAt = clock.GetUtcNow(), Reason = Short(reason, 200) });
        else db.ChatMutes.Remove(row!);
        await WriteAsync(viewer, muted ? "chat.person.muted" : "chat.person.unmuted", "user", userId.ToString("D"), token);
        await db.SaveChangesAsync(token);
        return Result<bool>.Success(true);
    }

    /// <summary>What was done in the company's chat, the newest first: who, what and when. Never what a message said.</summary>
    public async Task<Result<IReadOnlyList<ChatAuditLine>>> AuditAsync(CancellationToken token)
    {
        var found = await ModeratorAsync(token, needsOpen: false);
        if (!found.IsSuccess) return Result<IReadOnlyList<ChatAuditLine>>.Failure(found.Error);
        if (!found.Value.Reach.WholeCompany) return Failure<IReadOnlyList<ChatAuditLine>>("chat.forbidden", "A auditoria do chat é do administrador da empresa.");
        var tenant = found.Value.Tenant;
        var rows = await db.AuditEntries.AsNoTracking().Where(item => item.TenantId == tenant && item.Action.StartsWith("chat."))
            .OrderByDescending(item => item.OccurredAt).Take(300).ToListAsync(token);
        var ids = rows.Select(row => row.ActorId).Concat(rows.Where(row => row.SubjectType == "user").Select(row => row.SubjectId))
            .Select(value => Guid.TryParse(value, out var id) ? id : Guid.Empty).Where(id => id != Guid.Empty).Distinct().ToArray();
        var people = await db.Users.AsNoTracking().Where(user => ids.Contains(user.Id))
            .Select(user => new { user.Id, user.DisplayName, user.TenantId }).ToDictionaryAsync(user => user.Id, token);
        string Name(string value) => Guid.TryParse(value, out var id) && people.TryGetValue(id, out var person)
            ? person.TenantId is null ? OperationName : person.DisplayName : value;
        return Result<IReadOnlyList<ChatAuditLine>>.Success(rows.Select(row => new ChatAuditLine(row.OccurredAt, row.Action,
            // who reports is never named (Lei 14.457/2022, art. 23, II)
            row.Action == "chat.message.reported" ? "Uma pessoa do grupo" : Name(row.ActorId),
            row.SubjectType == "user" ? Name(row.SubjectId) : row.SubjectId)).ToArray());
    }

    private async Task<string?> PictureOfAsync(Guid userId, CancellationToken token) =>
        await db.UserPictures.AsNoTracking().Where(item => item.UserId == userId).Select(item => item.Version).SingleOrDefaultAsync(token) is { } version
            ? UserPictureEntity.Link(userId, version) : null;

    private async Task<long> LastAsync(Guid tenant, Guid? unit, CancellationToken token)
    {
        var key = unit ?? Guid.Empty;
        if (pulse.Last(tenant, key) is { } kept) return kept;
        var last = await db.ChatMessages.AsNoTracking().Where(item => item.TenantId == tenant && item.UnitId == unit)
            .MaxAsync(item => (long?)item.Id, token) ?? 0;
        pulse.Keep(tenant, key, last);
        return last;
    }

    private async Task MarkAsync(Viewer viewer, Guid? unit, long lastId, CancellationToken token)
    {
        var key = unit ?? Guid.Empty;
        var row = await db.ChatReads.SingleOrDefaultAsync(item => item.UserId == viewer.User && item.TenantId == viewer.Tenant && item.GroupId == key, token);
        if (row is null) db.ChatReads.Add(new ChatReadEntity { UserId = viewer.User, TenantId = viewer.Tenant, GroupId = key, LastReadId = lastId });
        else if (row.LastReadId < lastId) row.LastReadId = lastId;
        else return;
        await db.SaveChangesAsync(token);
    }

    /// <summary>The groups the viewer is in: the general one first, then the units by name.</summary>
    private async Task<IReadOnlyList<(Guid? Unit, string Name)>> GroupsAsync(Viewer viewer, CancellationToken token)
    {
        // a participant is in their own unit's; a coordinator also in the ones they coordinate; who administers, in all of them
        var every = viewer.Reach.WholeCompany;
        var reached = viewer.Reach.Units?.ToArray() ?? [];
        var units = await db.CompanyUnits.AsNoTracking()
            .Where(unit => unit.TenantId == viewer.Tenant && unit.IsActive && !unit.ChatDisabled && (every || unit.Id == viewer.UnitId || reached.Contains(unit.Id)))
            .OrderBy(unit => unit.Name).Select(unit => new Unit(unit.Id, unit.Name)).ToListAsync(token);
        return [(null, "Geral"), .. units.Select(unit => ((Guid?)unit.Id, unit.Name))];
    }

    private async Task<bool> SeesAsync(Viewer viewer, Guid? unit, CancellationToken token) =>
        unit is null || ((viewer.Reach.Covers(unit) || unit == viewer.UnitId) &&
            await db.CompanyUnits.AsNoTracking().AnyAsync(item => item.Id == unit && item.TenantId == viewer.Tenant && item.IsActive && !item.ChatDisabled, token));

    /// <summary>
    /// The messages that are theirs to moderate: all of them for the administration; for a coordinator, what is in the
    /// groups of their units and, in the general one, what the people of their units wrote.
    /// </summary>
    private IQueryable<ChatMessageEntity> Moderated(Viewer viewer, IQueryable<ChatMessageEntity> messages)
    {
        var own = messages.Where(item => item.TenantId == viewer.Tenant);
        if (viewer.Reach.Units is not { } reached) return own;
        var units = reached.ToArray();
        return own.Where(item => item.UnitId != null ? units.Contains(item.UnitId.Value)
            : !item.FromOperation && db.Users.Any(user => user.Id == item.AuthorId && user.TenantId == viewer.Tenant && user.UnitId != null && units.Contains(user.UnitId.Value)));
    }

    private sealed record Place(Guid? Unit);

    private async Task<Result<Place>> GroupAsync(Viewer viewer, string? group, CancellationToken token)
    {
        if (string.Equals(group, General, StringComparison.OrdinalIgnoreCase)) return Result<Place>.Success(new Place(null));
        return Guid.TryParse(group, out var unit) && await SeesAsync(viewer, unit, token)
            ? Result<Place>.Success(new Place(unit))
            : Failure<Place>("chat.not_found", "O grupo não foi encontrado.");
    }

    private async Task<Result<Viewer>> ModeratorAsync(CancellationToken token, bool needsOpen = true)
    {
        var found = needsOpen ? await OpenViewerAsync(token) : await ViewerAsync(token);
        if (!found.IsSuccess) return found;
        return found.Value.Moderates ? found : Failure<Viewer>("chat.forbidden", "Só a administração da empresa modera o chat.");
    }

    private async Task<Result<Viewer>> OpenViewerAsync(CancellationToken token)
    {
        var found = await ViewerAsync(token);
        if (!found.IsSuccess) return found;
        return found.Value.Available ? found : Failure<Viewer>("chat.unavailable", "O chat não está disponível para esta empresa.");
    }

    private async Task<Result<Viewer>> ViewerAsync(CancellationToken token)
    {
        if (tenantContext.CurrentTenantId is not { IsEmpty: false } tenant || !Guid.TryParse(actor.UserId, out var userId))
            return Failure<Viewer>("chat.unavailable", "O chat não está disponível.");
        var operation = actor.IsInRole(PlatformRoles.PlatformOperator);
        var user = await db.Users.AsNoTracking().Where(item => item.Id == userId)
            .Select(item => new { item.TenantId, item.UnitId, item.DisplayName, item.IsActive }).SingleOrDefaultAsync(token);
        if (user is null || !user.IsActive || (!operation && user.TenantId != tenant.Value))
            return Failure<Viewer>("chat.forbidden", "Você não participa do chat desta empresa.");
        var company = await db.Tenants.AsNoTracking().Where(item => item.Id == tenant.Value)
            .Select(item => new { item.Plan, item.ChatEnabled, item.HelpDisabled, item.IsActive }).SingleOrDefaultAsync(token);
        var available = company is { IsActive: true, ChatEnabled: true } && Enum.IsDefined(typeof(CompanyPlan), company.Plan) &&
            CompanyCapabilities.For((CompanyPlan)company.Plan).Chat;
        return Result<Viewer>.Success(new Viewer(tenant.Value, userId, user.DisplayName, operation ? null : user.UnitId, operation, await companyReach.CurrentAsync(token), available,
            company is { IsActive: true, HelpDisabled: false }));
    }

    private Task WriteAsync(Viewer viewer, string action, string subjectType, string subjectId, CancellationToken token) =>
        audit.WriteAsync(new AuditRecord(viewer.User.ToString("D"), new TenantId(viewer.Tenant), action, subjectType, subjectId, clock.GetUtcNow()), token);

    private static string? Short(string? text, int length)
    {
        var value = ChatTextGuard.Clean(text);
        return string.IsNullOrEmpty(value) ? null : value.Length > length ? value[..length] : value;
    }

    private static Result<T> Failure<T>(string code, string message) where T : notnull => Result<T>.Failure(new DomainError(code, message));
}
