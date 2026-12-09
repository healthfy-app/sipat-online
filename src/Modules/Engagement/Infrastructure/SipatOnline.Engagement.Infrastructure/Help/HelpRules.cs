using SipatOnline.Engagement.Application.Help;
using SipatOnline.Engagement.Infrastructure.Comments;
using SipatOnline.Engagement.Infrastructure.Chat;
using SipatOnline.Infrastructure.Help;
using SipatOnline.Infrastructure.Comments;
using SipatOnline.Infrastructure;
using System.Globalization;
using Microsoft.EntityFrameworkCore;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Infrastructure.Chat;
using SipatOnline.Infrastructure.Identity;
using SipatOnline.Infrastructure.Profile;

namespace SipatOnline.Engagement.Infrastructure.Help;

/// <summary>
/// What every side of the help shares: who is asking, what may be written, how a request goes from one hand to the other,
/// and how it is read. Nothing here decides whose request it is; each service only brings the ones its people reach.
/// </summary>
public sealed class HelpRules(PlatformDbContext db, ITenantContext tenantContext, ICurrentActor actor, ICompanyReach companyReach, IAuditTrail audit, ChatPulse pulse, TimeProvider clock)
{
    public const int MaximumLength = HelpStorage.MaximumLength;
    public const int ExcerptLength = HelpStorage.ExcerptLength;
    public const int ContextLength = HelpStorage.ContextLength;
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
            Excerpt = HelpWords.ExcerptOf(body),
            Status = HelpStatus.Waiting,
            OpenedAt = now,
            LastMessageAt = now,
            WaitingSince = now,
            Page = await HelpPlaces.OfAsync(db, viewer.Tenant, ask.Page, token),
            Device = HelpWords.Line(ask.Device)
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

    public Task WriteAsync(Guid by, HelpRequestEntity request, string what, CancellationToken token) =>
        audit.WriteAsync(new AuditRecord(by.ToString("D"), new TenantId(request.TenantId), $"help.{(request.ToOperation ? "support" : "request")}.{what}",
            "help-request", request.Id.ToString(CultureInfo.InvariantCulture), clock.GetUtcNow()), token);

    public static Result<T> NotFound<T>() where T : notnull => Failure<T>("help.not_found", "O pedido não foi encontrado.");

    public static Result<T> Forbidden<T>(string message) where T : notnull => Failure<T>("help.forbidden", message);

    public static Result<T> Failure<T>(string code, string message) where T : notnull => Result<T>.Failure(new DomainError(code, message));

    private static HelpMessageEntity Message(HelpRequestEntity request, Guid author, HelpSide side, string body, DateTimeOffset now) => new()
    {
        RequestId = request.Id,
        TenantId = request.TenantId,
        AuthorId = author,
        Side = side,
        Body = body,
        SentAt = now
    };
}
