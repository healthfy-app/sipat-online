using System.Globalization;
using Microsoft.EntityFrameworkCore;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Infrastructure.Chat;
using SipatOnline.Infrastructure.Identity;
using SipatOnline.Infrastructure.Profile;

namespace SipatOnline.Infrastructure.Help;

/// <summary>Who is at the help of a company, and what they are there.</summary>
/// <param name="Enabled">The people of the company may ask its administration. What the administration asks the operation does not depend on it.</param>
public sealed record HelpViewer(Guid Tenant, Guid User, bool Operation, CompanyReach Reach, bool Enabled)
{
    /// <summary>Administers the whole company: answers everyone, and asks the operation instead of asking itself.</summary>
    public bool Administers => Reach.WholeCompany;

    /// <summary>Answers someone: everyone, or (a coordinator) the collaborators of their units.</summary>
    public bool Answers => Reach.Manages;

    /// <summary>The side they are on when they answer a person of the company.</summary>
    public HelpSide AnswersAs => Operation ? HelpSide.Operation : HelpSide.Company;
}

/// <summary>What someone asks. <paramref name="Page"/> is the address they were at; it is kept by its name.</summary>
public sealed record HelpAsk(string? Subject, string? Text, string? Page = null, string? Device = null, long? OriginId = null);

/// <param name="Side">requester, company or operation.</param>
/// <param name="By">Who of the operation wrote it; only the operation knows.</param>
public sealed record HelpMessage(long Id, string Side, string Author, string? Picture, bool Mine, string Body, DateTimeOffset SentAt, string? By);

/// <summary>The other request one is tied to: the person's the support is about, or the support asked about the person's.</summary>
public sealed record HelpReference(long Id, string Requester, string Subject, string Excerpt, string Status);

/// <summary>A request with its conversation.</summary>
/// <param name="Asking">Whoever reads is on the side that asked.</param>
/// <param name="CanAnswer">Whoever reads is one of those who answer it.</param>
/// <param name="Company">Only for the operation, which reads every company's.</param>
public sealed record HelpThread(long Id, string Subject, string Status, bool ToOperation, bool Asking, bool CanAnswer, DateTimeOffset OpenedAt,
    DateTimeOffset? WaitingSince, string Requester, string? Picture, string? Unit, string? Sector, string? Company, Guid CompanyId, string? Page, string? Device,
    HelpReference? Origin, HelpReference? Support, Guid? ArticleId, IReadOnlyList<HelpMessage> Messages);

/// <summary>A request in a list.</summary>
/// <param name="Unread">There is an answer the side that asked has not read.</param>
public sealed record HelpRow(long Id, string Subject, string Status, string Excerpt, string Requester, string? Picture, string? Unit, string? Company,
    Guid CompanyId, bool ToOperation, DateTimeOffset OpenedAt, DateTimeOffset LastMessageAt, DateTimeOffset? WaitingSince, bool Unread);

/// <summary>A page of a list, and whether there is more after it.</summary>
public sealed record HelpRows(IReadOnlyList<HelpRow> Items, bool More);

/// <summary>
/// The help as the chat shows it, with everything that is new, so the chat asks for nothing else. <paramref name="Asks"/>:
/// the person asks the administration of the company; <paramref name="Answers"/>: they answer people. The administration
/// answers everyone and asks the operation (<paramref name="Support"/>); a coordinator does both: answers the people of
/// their units and asks the administration.
/// </summary>
/// <param name="Waiting">The people who wait for who answers.</param>
/// <param name="Unread">The answers not read: to the person, or to the company's support.</param>
/// <param name="Open">What the person, or the company at the operation, asked and is not over.</param>
public sealed record ChatHelp(bool Asks, bool Answers, int Waiting, int Unread, int Open, bool Support = false);

/// <summary>Who reads a request, and from where: it decides what of it they see.</summary>
public sealed record HelpReader(Guid User, bool Asking, bool CanAnswer, bool Operation, bool SeesTies);

/// <summary>
/// What every side of the help shares: who is asking, what may be written, how a request goes from one hand to the other,
/// and how it is read. Nothing here decides whose request it is; each service only brings the ones its people reach.
/// </summary>
public sealed class HelpRules(PlatformDbContext db, ITenantContext tenantContext, ICurrentActor actor, ICompanyReach companyReach, IAuditTrail audit, ChatPulse pulse, TimeProvider clock)
{
    public const int MaximumLength = 2000;
    public const int ExcerptLength = 160;
    public const int ContextLength = 200;
    public const int PageSize = 30;

    /// <summary>How many requests may wait at the same time: of a person, and of a company at the operation.</summary>
    public const int MaximumOfPerson = 5;
    public const int MaximumOfCompany = 20;

    /// <summary>How many messages a request may have before who asked has to open another one. Who answers still can, to end it.</summary>
    public const int MaximumMessages = 300;

    /// <summary>The same words again within this time are the same message: a second tap, or a retry on a bad connection.</summary>
    private static readonly TimeSpan SameWords = TimeSpan.FromMinutes(2);

    public async Task<Result<HelpViewer>> ViewerAsync(CancellationToken token)
    {
        if (tenantContext.CurrentTenantId is not { IsEmpty: false } tenant || !Guid.TryParse(actor.UserId, out var userId))
            return Forbidden<HelpViewer>("Entre no portal da sua empresa para pedir ajuda.");
        var operation = actor.IsInRole(PlatformRoles.PlatformOperator);
        var user = await db.Users.AsNoTracking().Where(item => item.Id == userId).Select(item => new { item.TenantId, item.IsActive }).SingleOrDefaultAsync(token);
        if (user is null || !user.IsActive || (!operation && user.TenantId != tenant.Value))
            return Forbidden<HelpViewer>("Você não participa desta empresa.");
        var enabled = await db.Tenants.AsNoTracking().AnyAsync(item => item.Id == tenant.Value && item.IsActive && !item.HelpDisabled, token);
        return Result<HelpViewer>.Success(new HelpViewer(tenant.Value, userId, operation, await companyReach.CurrentAsync(token), enabled));
    }

    /// <summary>
    /// What the people of the company asked that is theirs to answer: all of it for the administration; for a coordinator,
    /// what the collaborators of their units asked. What a coordinator (or an administrator) asks only the administration sees.
    /// </summary>
    public IQueryable<HelpRequestEntity> ToAnswer(Guid tenant, CompanyReach reach)
    {
        var asked = db.HelpRequests.Where(item => item.TenantId == tenant && !item.ToOperation);
        if (reach.WholeCompany) return asked;
        var people = db.People(tenant).Within(reach.Narrow(PeopleScope.Everyone));
        var above = people.OnlyAdministrators(db).Select(user => user.Id);
        return asked.Where(item => people.Any(user => user.Id == item.RequesterId) && !above.Contains(item.RequesterId) &&
            !db.UnitCoordinators.Any(row => row.UserId == item.RequesterId));
    }

    /// <summary>The help as the chat of the company shows it to one of its people, or to the operation inside it.</summary>
    public async Task<ChatHelp> ChannelAsync(Guid tenant, Guid user, bool operation, CompanyReach reach, bool enabled, CancellationToken token)
    {
        if (!reach.WholeCompany && !enabled) return new ChatHelp(false, false, 0, 0, 0);
        var all = db.HelpRequests.AsNoTracking().Where(item => item.TenantId == tenant);
        if (!reach.WholeCompany)
        {
            var waiting = reach.Manages ? await ToAnswer(tenant, reach).CountAsync(item => item.Status == HelpStatus.Waiting, token) : 0;
            var mine = await all.Where(item => item.RequesterId == user && !item.ToOperation && (item.Status != HelpStatus.Closed || item.LastAnswerId > item.RequesterReadId))
                .Select(item => new { Open = item.Status != HelpStatus.Closed, Unread = item.LastAnswerId > item.RequesterReadId }).ToListAsync(token);
            return new ChatHelp(true, reach.Manages, waiting, mine.Count(item => item.Unread), mine.Count(item => item.Open));
        }

        var found = await all.Where(item => item.ToOperation ? item.Status != HelpStatus.Closed || item.LastAnswerId > item.RequesterReadId : item.Status == HelpStatus.Waiting)
            .GroupBy(item => new { item.ToOperation, Open = item.Status != HelpStatus.Closed, Unread = item.LastAnswerId > item.RequesterReadId })
            .Select(group => new { group.Key.ToOperation, group.Key.Open, group.Key.Unread, Count = group.Count() }).ToListAsync(token);
        return new ChatHelp(false, true, found.Where(item => !item.ToOperation).Sum(item => item.Count),
            // what the operation answered is news for the company, not for the operation looking at it
            operation ? 0 : found.Where(item => item.ToOperation && item.Unread).Sum(item => item.Count),
            found.Where(item => item.ToOperation && item.Open).Sum(item => item.Count), Support: true);
    }

    /// <summary>The operation at its own address, looking at every company.</summary>
    public Result<Guid> Operation() =>
        actor.IsInRole(PlatformRoles.PlatformOperator) && tenantContext.CurrentTenantId is null && Guid.TryParse(actor.UserId, out var user)
            ? Result<Guid>.Success(user) : Forbidden<Guid>("Somente a operação atende ao suporte das empresas.");

    /// <summary>The text as it will be kept, or why it cannot be. Only who asked and who answers read it, so no word or link is refused.</summary>
    public Result<string> Check(Guid user, string? text)
    {
        var tooLong = $"O texto pode ter até {MaximumLength} caracteres.";
        if (text is { Length: > MaximumLength * 2 }) return Failure<string>("help.too_long", tooLong);
        var body = ChatTextGuard.Clean(text);
        if (body.Length == 0) return Failure<string>("help.empty", "Escreva antes de enviar.");
        if (body.Length > MaximumLength) return Failure<string>("help.too_long", tooLong);
        return pulse.MayWrite(user) ? Result<string>.Success(body)
            : Failure<string>("help.too_fast", "Muitas mensagens em pouco tempo. Espere um instante e envie de novo.");
    }

    /// <summary>Opens a request. The same words sent again a moment later give the request that is already there.</summary>
    public async Task<Result<HelpRequestEntity>> OpenAsync(HelpViewer viewer, HelpAsk ask, bool toOperation, long? originId, CancellationToken token)
    {
        var checkedText = Check(viewer.User, ask.Text);
        if (!checkedText.IsSuccess) return Result<HelpRequestEntity>.Failure(checkedText.Error);
        var body = checkedText.Value;
        var now = clock.GetUtcNow();
        var since = now - SameWords;
        var waiting = db.HelpRequests.Where(item => item.TenantId == viewer.Tenant && item.ToOperation == toOperation && item.Status == HelpStatus.Waiting);
        var mine = waiting.Where(item => item.RequesterId == viewer.User);
        if (await mine.Where(item => item.OpenedAt > since && item.OriginId == originId && db.HelpMessages.Any(message => message.RequestId == item.Id && message.Body == body))
            .OrderByDescending(item => item.Id).FirstOrDefaultAsync(token) is { } same)
            return Result<HelpRequestEntity>.Success(same);
        if (await (toOperation ? waiting : mine).CountAsync(token) >= (toOperation ? MaximumOfCompany : MaximumOfPerson))
            return Failure<HelpRequestEntity>("help.too_many", toOperation
                ? "A sua empresa já tem muitos pedidos esperando resposta. Continue a conversa em um deles."
                : "Você já tem pedidos esperando resposta. Continue a conversa em um deles.");

        await using var transaction = await db.Database.BeginTransactionAsync(token);
        var request = new HelpRequestEntity
        {
            TenantId = viewer.Tenant,
            RequesterId = viewer.User,
            ToOperation = toOperation,
            OriginId = originId,
            Subject = HelpSubjects.Of(ask.Subject, toOperation),
            Excerpt = ExcerptOf(body),
            Status = HelpStatus.Waiting,
            OpenedAt = now,
            LastMessageAt = now,
            WaitingSince = now,
            Page = await PlaceAsync(viewer.Tenant, ask.Page, token),
            Device = Line(ask.Device)
        };
        db.HelpRequests.Add(request);
        await db.SaveChangesAsync(token);
        db.HelpMessages.Add(Message(request, viewer.User, HelpSide.Requester, body, now));
        await WriteAsync(viewer.User, request, "opened", token);
        await db.SaveChangesAsync(token);
        await transaction.CommitAsync(token);
        return Result<HelpRequestEntity>.Success(request);
    }

    /// <summary>One more message: from who asked, it waits again (even one that had ended); from who answers, it is answered.</summary>
    public async Task<Result<HelpRequestEntity>> AddAsync(HelpRequestEntity request, Guid author, HelpSide side, string? text, CancellationToken token)
    {
        var checkedText = Check(author, text);
        if (!checkedText.IsSuccess) return Result<HelpRequestEntity>.Failure(checkedText.Error);
        var body = checkedText.Value;
        var now = clock.GetUtcNow();
        var last = await db.HelpMessages.AsNoTracking().Where(item => item.RequestId == request.Id).OrderByDescending(item => item.Id).FirstOrDefaultAsync(token);
        if (last is not null && last.AuthorId == author && last.Side == side && last.Body == body && now - last.SentAt < SameWords && request.Status != HelpStatus.Closed)
            return Result<HelpRequestEntity>.Success(request);
        if (side == HelpSide.Requester && await db.HelpMessages.CountAsync(item => item.RequestId == request.Id, token) >= MaximumMessages)
            return Failure<HelpRequestEntity>("help.too_many", "Esta conversa já tem muitas mensagens. Abra um novo pedido.");

        await using var transaction = await db.Database.BeginTransactionAsync(token);
        var message = Message(request, author, side, body, now);
        db.HelpMessages.Add(message);
        request.LastMessageAt = now;
        request.ClosedAt = null;
        request.ClosedBy = null;
        if (side == HelpSide.Requester)
        {
            request.Status = HelpStatus.Waiting;
            request.WaitingSince ??= now;
            await db.SaveChangesAsync(token);
        }
        else
        {
            request.Status = HelpStatus.Answered;
            request.WaitingSince = null;
            request.FirstAnsweredAt ??= now;
            await WriteAsync(author, request, "answered", token);
            await db.SaveChangesAsync(token);
            request.LastAnswerId = message.Id;
            await db.SaveChangesAsync(token);
        }

        await transaction.CommitAsync(token);
        return Result<HelpRequestEntity>.Success(request);
    }

    /// <summary>It is over, for whichever side says so; what was said stays, and writing in it opens it again.</summary>
    public async Task CloseAsync(HelpRequestEntity request, Guid by, CancellationToken token)
    {
        if (request.Status == HelpStatus.Closed) return;
        request.Status = HelpStatus.Closed;
        request.WaitingSince = null;
        request.ClosedAt = clock.GetUtcNow();
        request.ClosedBy = by;
        await WriteAsync(by, request, "closed", token);
        await db.SaveChangesAsync(token);
    }

    /// <summary>The side that asked has read up to here. It never goes back, nor past what there is.</summary>
    public async Task ReadAsync(HelpRequestEntity request, long lastId, CancellationToken token)
    {
        var read = Math.Min(lastId, request.LastAnswerId);
        if (read <= request.RequesterReadId) return;
        request.RequesterReadId = read;
        await db.SaveChangesAsync(token);
    }

    public async Task<HelpThread> ThreadAsync(HelpRequestEntity request, HelpReader reader, CancellationToken token)
    {
        var messages = await db.HelpMessages.AsNoTracking().Where(item => item.RequestId == request.Id).OrderBy(item => item.Id).ToListAsync(token);
        var people = await PeopleAsync(messages.Select(item => item.AuthorId).Append(request.RequesterId), token);
        var requester = people.GetValueOrDefault(request.RequesterId);
        var origin = reader.SeesTies && request.OriginId is { } originId
            ? await ReferenceAsync(db.HelpRequests.AsNoTracking().Where(item => item.Id == originId), token) : null;
        var support = reader.SeesTies && !request.ToOperation
            ? await ReferenceAsync(db.HelpRequests.AsNoTracking().Where(item => item.OriginId == request.Id && item.ToOperation).OrderByDescending(item => item.Id).Take(1), token) : null;
        var company = reader.Operation ? await db.Tenants.AsNoTracking().Where(item => item.Id == request.TenantId).Select(item => item.Name).SingleOrDefaultAsync(token) : null;
        return new HelpThread(request.Id, request.Subject, Name(request.Status), request.ToOperation, reader.Asking, reader.CanAnswer, request.OpenedAt,
            request.WaitingSince, requester?.Name ?? Unknown, requester?.Picture, requester?.Unit, requester?.Sector, company, request.TenantId, request.Page, request.Device,
            origin, support, reader.Operation ? request.ArticleId : null, messages.Select(item =>
            {
                var author = people.GetValueOrDefault(item.AuthorId);
                return item.Side == HelpSide.Operation
                    ? new HelpMessage(item.Id, Name(item.Side), ChatService.OperationName, null, item.AuthorId == reader.User, item.Body, item.SentAt, reader.Operation ? author?.Name : null)
                    : new HelpMessage(item.Id, Name(item.Side), author?.Name ?? Unknown, author?.Picture, item.AuthorId == reader.User, item.Body, item.SentAt, null);
            }).ToArray());
    }

    /// <summary>The page of a list that starts at <paramref name="offset"/>, as it is read. <paramref name="companies"/>: with the name of each one's company.</summary>
    public async Task<HelpRows> RowsAsync(IQueryable<HelpRequestEntity> requests, int offset, bool companies, CancellationToken token)
    {
        var found = await requests.Skip(Math.Max(0, offset)).Take(PageSize + 1).ToListAsync(token);
        var page = found.Take(PageSize).ToArray();
        var people = await PeopleAsync(page.Select(item => item.RequesterId), token);
        var tenants = page.Select(item => item.TenantId).Distinct().ToArray();
        var names = companies ? await db.Tenants.AsNoTracking().Where(item => tenants.Contains(item.Id)).ToDictionaryAsync(item => item.Id, item => item.Name, token) : [];
        return new HelpRows(page.Select(item =>
        {
            var requester = people.GetValueOrDefault(item.RequesterId);
            return new HelpRow(item.Id, item.Subject, Name(item.Status), item.Excerpt, requester?.Name ?? Unknown, requester?.Picture, requester?.Unit,
                names.GetValueOrDefault(item.TenantId), item.TenantId, item.ToOperation, item.OpenedAt, item.LastMessageAt, item.WaitingSince, item.LastAnswerId > item.RequesterReadId);
        }).ToArray(), found.Count > PageSize);
    }

    /// <summary>Only the ones about a subject, and where someone's name or anything said has these words.</summary>
    public IQueryable<HelpRequestEntity> Matching(IQueryable<HelpRequestEntity> requests, string? subject, string? search)
    {
        if (!string.IsNullOrWhiteSpace(subject)) requests = requests.Where(item => item.Subject == subject);
        if (string.IsNullOrWhiteSpace(search)) return requests;
        var pattern = $"%{search.Trim().Replace("\\", "\\\\", StringComparison.Ordinal).Replace("%", "\\%", StringComparison.Ordinal).Replace("_", "\\_", StringComparison.Ordinal)}%";
        return requests.Where(item => db.Users.Any(user => user.Id == item.RequesterId && EF.Functions.ILike(user.DisplayName, pattern, "\\")) ||
            db.HelpMessages.Any(message => message.RequestId == item.Id && EF.Functions.ILike(message.Body, pattern, "\\")));
    }

    /// <summary>Who waits comes first by who waits the longest; what does not wait, by what moved last.</summary>
    public static IQueryable<HelpRequestEntity> Ordered(IQueryable<HelpRequestEntity> requests, HelpStatus? status) => status == HelpStatus.Waiting
        ? requests.OrderBy(item => item.WaitingSince).ThenBy(item => item.Id)
        : requests.OrderByDescending(item => item.LastMessageAt).ThenByDescending(item => item.Id);

    public static HelpStatus? StatusOf(string? view) => view switch
    {
        "waiting" => HelpStatus.Waiting,
        "answered" => HelpStatus.Answered,
        "closed" => HelpStatus.Closed,
        _ => null
    };

    public Task WriteAsync(Guid by, HelpRequestEntity request, string what, CancellationToken token) =>
        audit.WriteAsync(new AuditRecord(by.ToString("D"), new TenantId(request.TenantId), $"help.{(request.ToOperation ? "support" : "request")}.{what}",
            "help-request", request.Id.ToString(CultureInfo.InvariantCulture), clock.GetUtcNow()), token);

    public static Result<T> NotFound<T>() where T : notnull => Failure<T>("help.not_found", "O pedido não foi encontrado.");

    public static Result<T> Forbidden<T>(string message) where T : notnull => Failure<T>("help.forbidden", message);

    public static Result<T> Failure<T>(string code, string message) where T : notnull => Result<T>.Failure(new DomainError(code, message));

    private const string Unknown = "Colaborador";

    private sealed record Person(string Name, string? Picture, string? Unit, string? Sector);

    private async Task<Dictionary<Guid, Person>> PeopleAsync(IEnumerable<Guid> ids, CancellationToken token)
    {
        var asked = ids.Distinct().ToArray();
        if (asked.Length == 0) return [];
        return (await db.Users.AsNoTracking().Where(user => asked.Contains(user.Id)).Select(user => new
        {
            user.Id,
            user.DisplayName,
            Unit = db.CompanyUnits.Where(unit => unit.Id == user.UnitId).Select(unit => unit.Name).FirstOrDefault(),
            Sector = db.CompanySectors.Where(sector => sector.Id == user.SectorId).Select(sector => sector.Name).FirstOrDefault(),
            Picture = db.UserPictures.Where(picture => picture.UserId == user.Id).Select(picture => picture.Version).FirstOrDefault()
        }).ToListAsync(token)).ToDictionary(user => user.Id,
            user => new Person(user.DisplayName, user.Picture is null ? null : UserPictureEntity.Link(user.Id, user.Picture), user.Unit, user.Sector));
    }

    private async Task<HelpReference?> ReferenceAsync(IQueryable<HelpRequestEntity> request, CancellationToken token)
    {
        var found = await request.Select(item => new
        {
            item.Id,
            item.Subject,
            item.Excerpt,
            item.Status,
            Requester = db.Users.Where(user => user.Id == item.RequesterId).Select(user => user.DisplayName).FirstOrDefault()
        }).SingleOrDefaultAsync(token);
        return found is null ? null : new HelpReference(found.Id, found.Requester ?? Unknown, found.Subject, found.Excerpt, Name(found.Status));
    }

    /// <summary>
    /// Where the person was, by its name. The address comes from the browser, so only the ones of our own screens say
    /// something; a day of a training is said by its name, and only when it is of the company.
    /// </summary>
    private async Task<string?> PlaceAsync(Guid tenant, string? address, CancellationToken token)
    {
        if (address is not { Length: > 0 and <= 300 } || address[0] != '/') return null;
        var parts = address.Split('/', StringSplitOptions.RemoveEmptyEntries);
        if (parts is ["learning", "tracks", var track, ..] && Guid.TryParse(track, out var trackId))
        {
            var day = await (from item in db.LearningTracks.AsNoTracking()
                             join training in db.SipatEvents.AsNoTracking() on item.SipatEventId equals training.Id
                             where item.Id == trackId && item.TenantId == tenant
                             select new { Training = training.Title, Day = item.DayTitle ?? item.Title }).SingleOrDefaultAsync(token);
            return day is null ? null : Line($"{day.Training} › {day.Day}");
        }

        if (parts is ["admin", "treinamentos", var event_, ..] && Guid.TryParse(event_, out var eventId))
        {
            var title = await db.SipatEvents.AsNoTracking().Where(item => item.Id == eventId && item.TenantId == tenant).Select(item => item.Title).SingleOrDefaultAsync(token);
            return title is null ? null : Line($"Conteúdos › {title}");
        }

        return parts switch
        {
            ["learning"] or ["learning", "treinamentos", ..] => "Meus treinamentos",
            ["learning", "certificates"] => "Meus certificados",
            ["learning", "ranking"] or ["admin", "ranking"] => "Ranking dos jogos",
            ["perfil"] => "Meu perfil",
            ["admin", "dashboard"] => "Visão geral",
            ["admin", "treinamentos"] => "Conteúdos",
            ["admin", "videos"] => "Vídeos da empresa",
            ["admin", "learning"] => "Colaboradores",
            ["admin", "administracao"] => "Administração",
            ["admin", "autocadastro"] => "Autocadastro",
            ["admin", "comentarios"] => "Comentários",
            ["admin", "cadastro"] => "Unidades e setores",
            ["admin", "appearance"] => "Identidade visual",
            _ => null
        };
    }

    private static HelpMessageEntity Message(HelpRequestEntity request, Guid author, HelpSide side, string body, DateTimeOffset now) => new()
    {
        RequestId = request.Id,
        TenantId = request.TenantId,
        AuthorId = author,
        Side = side,
        Body = body,
        SentAt = now
    };

    private static string ExcerptOf(string body)
    {
        var line = string.Join(' ', body.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
        return line.Length <= ExcerptLength ? line : $"{Cut(line, ExcerptLength - 1).TrimEnd()}…";
    }

    private static string? Line(string? text)
    {
        if (text is null or { Length: > ContextLength * 10 }) return null;
        var line = string.Join(' ', ChatTextGuard.Clean(text).Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
        return line.Length == 0 ? null : Cut(line, ContextLength);
    }

    /// <summary>Never in the middle of a character that takes two.</summary>
    private static string Cut(string text, int length) =>
        text.Length <= length ? text : text[..(char.IsHighSurrogate(text[length - 1]) ? length - 1 : length)];

    private static string Name(HelpStatus status) => status switch { HelpStatus.Waiting => "waiting", HelpStatus.Answered => "answered", _ => "closed" };

    private static string Name(HelpSide side) => side switch { HelpSide.Requester => "requester", HelpSide.Company => "company", _ => "operation" };
}

/// <summary>How long a request is kept, and how long one that was answered waits for who asked.</summary>
public static class HelpRetention
{
    /// <summary>After the last message; a year, so what was asked in one SIPAT is still there in the next.</summary>
    public static readonly TimeSpan Kept = TimeSpan.FromDays(365);

    /// <summary>An answered request nobody wrote in for this long is over.</summary>
    public static readonly TimeSpan Quiet = TimeSpan.FromDays(10);

    public static async Task<int> PurgeAsync(PlatformDbContext db, DateTimeOffset now, CancellationToken token)
    {
        var quiet = now - Quiet;
        await db.HelpRequests.Where(item => item.Status == HelpStatus.Answered && item.LastMessageAt < quiet)
            .ExecuteUpdateAsync(set => set.SetProperty(item => item.Status, HelpStatus.Closed).SetProperty(item => item.ClosedAt, now), token);
        var limit = now - Kept;
        return await db.HelpRequests.Where(item => item.LastMessageAt < limit).ExecuteDeleteAsync(token);
    }
}
