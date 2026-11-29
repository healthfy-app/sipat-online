using System.Security.Cryptography;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Infrastructure.Comments;
using SipatOnline.Infrastructure.Tenancy;

namespace SipatOnline.Infrastructure.Chat;

public sealed record ChatUnitSwitch(Guid Id, string Name, bool Enabled);

/// <summary><paramref name="InPlan"/>: the company's plan has the chat; without it the switch does nothing.</summary>
public sealed record ChatCompanySwitch(Guid Id, string Name, string Plan, bool InPlan, bool Enabled, IReadOnlyList<ChatUnitSwitch> Units);

public sealed record ChatBlockedWord(Guid Id, string Word);

/// <summary>
/// What only the operation decides about the chat: which companies have it on, which units of a company are left out,
/// and the words nobody gets through. Everything it changes goes to the audit trail.
/// </summary>
public sealed class ChatAdministrationService(PlatformDbContext db, ITenantContext tenantContext, ICurrentActor actor, IAuditTrail audit,
    ChatPulse pulse, TimeProvider clock)
{
    public const int MaximumWords = 2000;

    public async Task<Result<IReadOnlyList<ChatCompanySwitch>>> CompaniesAsync(CancellationToken token)
    {
        if (Guard() is { } denied) return Result<IReadOnlyList<ChatCompanySwitch>>.Failure(denied);
        var companies = await db.Tenants.AsNoTracking().Where(item => item.IsActive).OrderBy(item => item.Name)
            .Select(item => new { item.Id, item.Name, item.Plan, item.ChatEnabled }).ToListAsync(token);
        var units = (await db.CompanyUnits.AsNoTracking().Where(item => item.IsActive).OrderBy(item => item.Name)
            .Select(item => new { item.TenantId, item.Id, item.Name, item.ChatDisabled }).ToListAsync(token)).ToLookup(item => item.TenantId);
        return Result<IReadOnlyList<ChatCompanySwitch>>.Success(companies.Select(company =>
        {
            var plan = Enum.IsDefined(typeof(CompanyPlan), company.Plan) ? (CompanyPlan)company.Plan : CompanyPlan.Bronze;
            return new ChatCompanySwitch(company.Id, company.Name, plan.ToString(), CompanyCapabilities.For(plan).Chat, company.ChatEnabled,
                units[company.Id].Select(unit => new ChatUnitSwitch(unit.Id, unit.Name, !unit.ChatDisabled)).ToArray());
        }).ToArray());
    }

    public async Task<Result<bool>> SetCompanyAsync(Guid companyId, bool enabled, CancellationToken token)
    {
        if (Guard() is { } denied) return Result<bool>.Failure(denied);
        var company = await db.Tenants.SingleOrDefaultAsync(item => item.Id == companyId, token);
        if (company is null) return Failure("chat.not_found", "A empresa não foi encontrada.");
        if (enabled && !(Enum.IsDefined(typeof(CompanyPlan), company.Plan) && CompanyCapabilities.For((CompanyPlan)company.Plan).Chat))
            return Failure("chat.plan.required", "O chat faz parte do plano Diamante. Mude o plano da empresa antes de ligar.");
        if (company.ChatEnabled != enabled)
        {
            company.ChatEnabled = enabled;
            await audit.WriteAsync(new AuditRecord(actor.UserId!, new TenantId(companyId), enabled ? "chat.enabled" : "chat.disabled", "tenant",
                companyId.ToString("D"), clock.GetUtcNow()), token);
            await db.SaveChangesAsync(token);
        }

        return Result<bool>.Success(true);
    }

    public async Task<Result<bool>> SetUnitAsync(Guid companyId, Guid unitId, bool enabled, CancellationToken token)
    {
        if (Guard() is { } denied) return Result<bool>.Failure(denied);
        var unit = await db.CompanyUnits.SingleOrDefaultAsync(item => item.Id == unitId && item.TenantId == companyId, token);
        if (unit is null) return Failure("chat.not_found", "A unidade não foi encontrada.");
        if (unit.ChatDisabled == enabled)
        {
            unit.ChatDisabled = !enabled;
            await audit.WriteAsync(new AuditRecord(actor.UserId!, new TenantId(companyId), enabled ? "chat.unit.enabled" : "chat.unit.disabled",
                "chat-group", unitId.ToString("D"), clock.GetUtcNow()), token);
            await db.SaveChangesAsync(token);
        }

        return Result<bool>.Success(true);
    }

    public async Task<Result<IReadOnlyList<ChatBlockedWord>>> WordsAsync(CancellationToken token)
    {
        if (Guard() is { } denied) return Result<IReadOnlyList<ChatBlockedWord>>.Failure(denied);
        return Result<IReadOnlyList<ChatBlockedWord>>.Success(await db.ChatBlockedWords.AsNoTracking().OrderBy(item => item.Word)
            .Select(item => new ChatBlockedWord(item.Id, item.Word)).ToListAsync(token));
    }

    /// <summary>Adds the words given (one or many); the ones already blocked are left as they are. Gives how many entered.</summary>
    public async Task<Result<IReadOnlyList<ChatBlockedWord>>> AddWordsAsync(IReadOnlyCollection<string>? words, CancellationToken token)
    {
        if (Guard() is { } denied) return Result<IReadOnlyList<ChatBlockedWord>>.Failure(denied);
        var wanted = (words ?? []).Select(word => (Word: (word ?? string.Empty).Trim(), Key: ChatWordFilter.Key(word)))
            .Where(item => item.Word.Length is > 0 and <= 60 && item.Key.Length >= 2)
            .GroupBy(item => item.Key).Select(group => group.First()).ToList();
        if (wanted.Count == 0)
            return Result<IReadOnlyList<ChatBlockedWord>>.Failure(new DomainError("chat.word.invalid", "Escreva palavras de 2 a 60 letras."));
        var known = (await db.ChatBlockedWords.AsNoTracking().Select(item => item.WordKey).ToListAsync(token)).ToHashSet();
        if (known.Count + wanted.Count > MaximumWords)
            return Result<IReadOnlyList<ChatBlockedWord>>.Failure(new DomainError("chat.word.too_many", $"A lista aceita até {MaximumWords} palavras."));
        var now = clock.GetUtcNow();
        var added = wanted.Where(item => !known.Contains(item.Key)).Select(item => new ChatBlockedWordEntity
        {
            Id = Guid.NewGuid(),
            Word = item.Word,
            WordKey = item.Key,
            CreatedAt = now,
            CreatedBy = Guid.Parse(actor.UserId!)
        }).ToList();
        if (added.Count > 0)
        {
            db.ChatBlockedWords.AddRange(added);
            await audit.WriteAsync(new AuditRecord(actor.UserId!, null, "chat.words.added", "chat-words", added.Count.ToString(System.Globalization.CultureInfo.InvariantCulture), now), token);
            await db.SaveChangesAsync(token);
            pulse.ForgetWords();
        }

        return Result<IReadOnlyList<ChatBlockedWord>>.Success(added.Select(item => new ChatBlockedWord(item.Id, item.Word)).ToArray());
    }

    public async Task<Result<bool>> RemoveWordAsync(Guid wordId, CancellationToken token)
    {
        if (Guard() is { } denied) return Result<bool>.Failure(denied);
        var word = await db.ChatBlockedWords.SingleOrDefaultAsync(item => item.Id == wordId, token);
        if (word is null) return Result<bool>.Success(true);
        db.ChatBlockedWords.Remove(word);
        await audit.WriteAsync(new AuditRecord(actor.UserId!, null, "chat.words.removed", "chat-words", "1", clock.GetUtcNow()), token);
        await db.SaveChangesAsync(token);
        pulse.ForgetWords();
        return Result<bool>.Success(true);
    }

    private DomainError? Guard() =>
        actor.IsInRole(PlatformRoles.PlatformOperator) && tenantContext.CurrentTenantId is null && Guid.TryParse(actor.UserId, out _)
            ? null : new DomainError("chat.forbidden", "Somente a operação decide onde o chat fica ligado.");

    private static Result<bool> Failure(string code, string message) => Result<bool>.Failure(new DomainError(code, message));
}

/// <summary>The profile picture of whoever is signed in, and of the people of the same company.</summary>
public sealed class ProfilePictureService(PlatformDbContext db, ITenantContext tenantContext, ICurrentActor actor, IAuditTrail audit,
    ChatPulse pulse, TimeProvider clock)
{
    /// <summary>Keeps the picture (a JPEG up to 400 KB and 1024 px, cleaned of its metadata) and gives its address.</summary>
    public async Task<Result<string>> SaveAsync(string? base64, CancellationToken token)
    {
        if (!Guid.TryParse(actor.UserId, out var userId)) return Failure("picture.forbidden", "Entre de novo para trocar a foto.");
        if (!pulse.MayWrite(userId)) return Failure("chat.too_fast", "Muitas trocas em pouco tempo. Espere um minuto.");
        byte[] sent;
        try { sent = Convert.FromBase64String(base64 ?? string.Empty); }
        catch (FormatException) { return Failure("picture.invalid", "O arquivo da foto não é válido."); }
        if (JpegPicture.Clean(sent) is not { } picture) return Failure("picture.invalid", "Envie uma foto em JPEG de até 400 KB.");

        var owner = await db.Users.AsNoTracking().Where(user => user.Id == userId).Select(user => new { user.TenantId }).SingleOrDefaultAsync(token);
        if (owner is null) return Failure("picture.forbidden", "Entre de novo para trocar a foto.");
        var row = await db.UserPictures.SingleOrDefaultAsync(item => item.UserId == userId, token);
        if (row is null) db.UserPictures.Add(row = new UserPictureEntity { UserId = userId });
        row.TenantId = owner.TenantId;
        row.Data = picture;
        row.Version = Convert.ToHexString(SHA256.HashData(picture)).ToLowerInvariant()[..16];
        row.UpdatedAt = clock.GetUtcNow();
        await audit.WriteAsync(new AuditRecord(actor.UserId!, tenantContext.CurrentTenantId, "profile.picture.changed", "user", userId.ToString("D"), row.UpdatedAt), token);
        await db.SaveChangesAsync(token);
        return Result<string>.Success(ChatService.PictureLink(userId, row.Version));
    }

    /// <summary>A person removes their own picture; the company's administrator or the operation removes anyone's of the company.</summary>
    public async Task<Result<bool>> RemoveAsync(Guid? ofUser, CancellationToken token)
    {
        if (!Guid.TryParse(actor.UserId, out var me)) return Result<bool>.Failure(new DomainError("picture.forbidden", "Entre de novo para remover a foto."));
        var target = ofUser ?? me;
        var row = await db.UserPictures.SingleOrDefaultAsync(item => item.UserId == target, token);
        if (row is null) return Result<bool>.Success(true);
        if (target != me)
        {
            var manages = actor.IsInRole(PlatformRoles.PlatformOperator) || actor.IsInRole(PlatformRoles.ClientAdmin) || actor.IsInRole(PlatformRoles.SuperAdmin);
            if (!manages || tenantContext.CurrentTenantId is not { IsEmpty: false } tenant || row.TenantId != tenant.Value)
                return Result<bool>.Failure(new DomainError("picture.forbidden", "Só a administração da empresa remove a foto de outra pessoa."));
        }

        db.UserPictures.Remove(row);
        await audit.WriteAsync(new AuditRecord(actor.UserId!, tenantContext.CurrentTenantId, target == me ? "profile.picture.removed" : "profile.picture.removed_by_moderation",
            "user", target.ToString("D"), clock.GetUtcNow()), token);
        await db.SaveChangesAsync(token);
        return Result<bool>.Success(true);
    }

    /// <summary>The picture of a person of the company of the request; null when there is none or it is of another company.</summary>
    public async Task<byte[]?> ReadAsync(Guid userId, CancellationToken token)
    {
        if (tenantContext.CurrentTenantId is not { IsEmpty: false } tenant) return null;
        return await db.UserPictures.AsNoTracking().Where(item => item.UserId == userId && item.TenantId == tenant.Value)
            .Select(item => item.Data).SingleOrDefaultAsync(token);
    }

    private static Result<string> Failure(string code, string message) => Result<string>.Failure(new DomainError(code, message));
}

/// <summary>What the platform keeps about whoever is signed in, for them to read and keep (LGPD, art. 18).</summary>
public sealed class PersonalDataService(PlatformDbContext db, ICurrentActor actor, IAuditTrail audit, ITenantContext tenantContext, TimeProvider clock)
{
    public async Task<object?> MineAsync(CancellationToken token)
    {
        if (!Guid.TryParse(actor.UserId, out var userId)) return null;
        var user = await db.Users.AsNoTracking().Where(item => item.Id == userId).Select(item => new
        {
            item.DisplayName,
            item.EmployeeIdentifier,
            item.RegistrationNumber,
            item.Email,
            item.Phone,
            item.CreatedAt,
            item.TenantId,
            item.UnitId,
            item.SectorId
        }).SingleOrDefaultAsync(token);
        if (user is null) return null;
        var company = await db.Tenants.AsNoTracking().Where(item => item.Id == user.TenantId).Select(item => item.Name).SingleOrDefaultAsync(token);
        var unit = await db.CompanyUnits.AsNoTracking().Where(item => item.Id == user.UnitId).Select(item => item.Name).SingleOrDefaultAsync(token);
        var sector = await db.CompanySectors.AsNoTracking().Where(item => item.Id == user.SectorId).Select(item => item.Name).SingleOrDefaultAsync(token);
        var messages = await db.ChatMessages.AsNoTracking().Where(item => item.AuthorId == userId).OrderBy(item => item.Id)
            .Select(item => new { enviadaEm = item.SentAt, texto = item.Body, removida = item.RemovedAt != null }).ToListAsync(token);
        var comments = await db.VideoComments.AsNoTracking().Where(item => item.AuthorId == userId).OrderBy(item => item.Id)
            .Select(item => new { enviadoEm = item.SentAt, video = item.VideoTitle, texto = item.Body, removido = item.RemovedAt != null }).ToListAsync(token);
        var videos = await db.LearningProgress.AsNoTracking().CountAsync(item => item.ParticipantId == userId, token);
        var games = await db.LearningActivityOutcomes.AsNoTracking().CountAsync(item => item.ParticipantId == userId, token);
        var certificates = await db.ParticipationCertificates.AsNoTracking().CountAsync(item => item.ParticipantId == userId, token);
        await audit.WriteAsync(new AuditRecord(actor.UserId!, tenantContext.CurrentTenantId, "privacy.my_data.exported", "user", userId.ToString("D"), clock.GetUtcNow()), token);
        await db.SaveChangesAsync(token);
        return new
        {
            geradoEm = clock.GetUtcNow(),
            empresa = company,
            cadastro = new
            {
                nome = user.DisplayName,
                login = user.EmployeeIdentifier,
                matricula = user.RegistrationNumber,
                email = user.Email,
                telefone = user.Phone,
                unidade = unit,
                setor = sector,
                criadoEm = user.CreatedAt
            },
            fotoDePerfil = await db.UserPictures.AsNoTracking().AnyAsync(item => item.UserId == userId, token),
            avisoDoChatConfirmadoEm = await db.ChatAcceptances.AsNoTracking().Where(item => item.UserId == userId).Select(item => (DateTimeOffset?)item.AcceptedAt).SingleOrDefaultAsync(token),
            treinamentos = new { videosComAndamento = videos, jogosEAtividades = games, certificados = certificates },
            mensagensDoChat = messages,
            comentariosNosVideos = comments
        };
    }
}

/// <summary>Once a day, what the chat and the comments kept longer than their time goes away for good, with its reports.</summary>
public sealed class ChatRetentionWorker(IServiceScopeFactory scopes, TimeProvider clock, ILogger<ChatRetentionWorker> logger) : BackgroundService
{
    public static readonly TimeSpan Kept = TimeSpan.FromDays(180);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await Task.Yield();
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await using var scope = scopes.CreateAsyncScope();
                var db = scope.ServiceProvider.GetRequiredService<PlatformDbContext>();
                var count = await PurgeAsync(db, clock.GetUtcNow(), stoppingToken);
                if (count > 0) logger.LogInformation("{Count} chat messages past their time were deleted", count);
                var comments = await CommentRetention.PurgeAsync(db, clock.GetUtcNow(), stoppingToken);
                if (comments > 0) logger.LogInformation("{Count} video comments past their time were deleted", comments);
                await Task.Delay(TimeSpan.FromHours(24), stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                return;
            }
            catch (Exception exception)
            {
                // the database out of reach, or not migrated yet while the API starts: tried again later
                logger.LogWarning(exception, "The chat retention could not run");
                try { await Task.Delay(TimeSpan.FromMinutes(10), stoppingToken); }
                catch (OperationCanceledException) { return; }
            }
        }
    }

    public static Task<int> PurgeAsync(PlatformDbContext db, DateTimeOffset now, CancellationToken token)
    {
        var limit = now - Kept;
        return db.ChatMessages.Where(item => item.SentAt < limit && item.PreservedAt == null).ExecuteDeleteAsync(token);
    }
}
