using System.Security.Cryptography;
using Microsoft.EntityFrameworkCore;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Infrastructure.Chat;
using SipatOnline.Infrastructure.Identity;

namespace SipatOnline.Infrastructure.Profile;

/// <summary>Who is signed in, as their own profile page shows it. What the company did not fill in is null.</summary>
/// <param name="Coordinates">The units they coordinate, if any.</param>
public sealed record MyProfile(string Name, string Login, string? Registration, string? Email, string? Phone, string? Unit, string? Sector,
    string? Company, string? Picture, IReadOnlyList<string> Coordinates, string? Avatar = null);

/// <summary>The profile of whoever is signed in. It depends on no other part of the platform being on.</summary>
public sealed class ProfileService(PlatformDbContext db, ICurrentActor actor)
{
    public async Task<MyProfile?> MineAsync(CancellationToken token)
    {
        if (!Guid.TryParse(actor.UserId, out var userId)) return null;
        var found = await db.Users.AsNoTracking().Where(user => user.Id == userId && user.IsActive).Select(user => new
        {
            user.DisplayName,
            user.EmployeeIdentifier,
            user.RegistrationNumber,
            user.Email,
            user.Phone,
            Unit = db.CompanyUnits.Where(unit => unit.Id == user.UnitId).Select(unit => unit.Name).FirstOrDefault(),
            Sector = db.CompanySectors.Where(sector => sector.Id == user.SectorId).Select(sector => sector.Name).FirstOrDefault(),
            Company = db.Tenants.Where(company => company.Id == user.TenantId).Select(company => company.Name).FirstOrDefault(),
            Picture = db.UserPictures.Where(picture => picture.UserId == user.Id).Select(picture => picture.Version).FirstOrDefault(),
            Avatar = db.UserAvatars.Where(avatar => avatar.UserId == user.Id).Select(avatar => avatar.Look).FirstOrDefault(),
            Coordinates = db.UnitCoordinators.Where(item => item.UserId == user.Id)
                .Join(db.CompanyUnits, item => item.UnitId, unit => unit.Id, (_, unit) => unit.Name).OrderBy(name => name).ToList()
        }).SingleOrDefaultAsync(token);
        return found is null ? null : new MyProfile(found.DisplayName, found.EmployeeIdentifier, found.RegistrationNumber, found.Email, found.Phone,
            found.Unit, found.Sector, found.Company, found.Picture is null ? null : UserPictureEntity.Link(userId, found.Picture), found.Coordinates, found.Avatar);
    }
}

/// <summary>The character whoever is signed in chose for themselves.</summary>
public sealed class ProfileAvatarService(PlatformDbContext db, ICurrentActor actor, ChatPulse pulse, TimeProvider clock)
{
    public async Task<Result<string>> SaveAsync(string? look, CancellationToken token)
    {
        if (!Guid.TryParse(actor.UserId, out var userId)) return Failure("avatar.forbidden", "Entre de novo para trocar o avatar.");
        if (!UserAvatarEntity.IsLook(look)) return Failure("avatar.invalid", "Escolha um dos personagens da lista.");
        if (!pulse.MayWrite(userId)) return Failure("avatar.too_fast", "Muitas trocas em pouco tempo. Espere um minuto.");
        var owner = await db.Users.AsNoTracking().Where(user => user.Id == userId).Select(user => new { user.TenantId }).SingleOrDefaultAsync(token);
        if (owner is null) return Failure("avatar.forbidden", "Entre de novo para trocar o avatar.");
        var row = await db.UserAvatars.SingleOrDefaultAsync(item => item.UserId == userId, token);
        if (row is null) db.UserAvatars.Add(row = new UserAvatarEntity { UserId = userId });
        row.TenantId = owner.TenantId;
        row.Look = look!;
        row.UpdatedAt = clock.GetUtcNow();
        await db.SaveChangesAsync(token);
        return Result<string>.Success(row.Look);
    }

    private static Result<string> Failure(string code, string message) => Result<string>.Failure(new DomainError(code, message));
}

/// <summary>The profile picture of whoever is signed in, and of the people of the same company.</summary>
public sealed class ProfilePictureService(PlatformDbContext db, ITenantContext tenantContext, ICurrentActor actor, ICompanyReach companyReach, IAuditTrail audit,
    ChatPulse pulse, TimeProvider clock)
{
    /// <summary>Keeps the picture (a JPEG up to 400 KB and 1024 px, cleaned of its metadata) and gives its address.</summary>
    public async Task<Result<string>> SaveAsync(string? base64, CancellationToken token)
    {
        if (!Guid.TryParse(actor.UserId, out var userId)) return Failure("picture.forbidden", "Entre de novo para trocar a foto.");
        if (!pulse.MayWrite(userId)) return Failure("picture.too_fast", "Muitas trocas em pouco tempo. Espere um minuto.");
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
        return Result<string>.Success(UserPictureEntity.Link(userId, row.Version));
    }

    /// <summary>A person removes their own picture; who administers the company (or their unit) removes the one of who they moderate.</summary>
    public async Task<Result<bool>> RemoveAsync(Guid? ofUser, CancellationToken token)
    {
        if (!Guid.TryParse(actor.UserId, out var me)) return Result<bool>.Failure(new DomainError("picture.forbidden", "Entre de novo para remover a foto."));
        var target = ofUser ?? me;
        var row = await db.UserPictures.SingleOrDefaultAsync(item => item.UserId == target, token);
        if (row is null) return Result<bool>.Success(true);
        if (target != me)
        {
            var reach = await companyReach.CurrentAsync(token);
            if (!reach.Manages || tenantContext.CurrentTenantId is not { IsEmpty: false } tenant || row.TenantId != tenant.Value ||
                !await CompanyLevels.MayModerateAsync(db, tenant.Value, reach, target, token))
                return Result<bool>.Failure(new DomainError("picture.forbidden", "Só a administração da empresa remove a foto de outra pessoa."));
        }

        db.UserPictures.Remove(row);
        await audit.WriteAsync(new AuditRecord(actor.UserId!, tenantContext.CurrentTenantId, target == me ? "profile.picture.removed" : "profile.picture.removed_by_moderation",
            "user", target.ToString("D"), clock.GetUtcNow()), token);
        await db.SaveChangesAsync(token);
        return Result<bool>.Success(true);
    }

    /// <summary>
    /// The picture of a person of the company of the request; null when there is none or it is of another company. The
    /// operation, which moderates every company, reads it by the person alone: an image cannot say which company it is of.
    /// </summary>
    public async Task<byte[]?> ReadAsync(Guid userId, CancellationToken token)
    {
        var operation = actor.IsInRole(PlatformRoles.PlatformOperator);
        var tenant = tenantContext.CurrentTenantId?.Value;
        if (!operation && tenant is null) return null;
        return await db.UserPictures.AsNoTracking().Where(item => item.UserId == userId && (operation || item.TenantId == tenant))
            .Select(item => item.Data).SingleOrDefaultAsync(token);
    }

    private static Result<string> Failure(string code, string message) => Result<string>.Failure(new DomainError(code, message));
}

/// <summary>What the platform keeps about whoever is signed in, for them to read and keep (LGPD, art. 18).</summary>
public sealed class PersonalDataService(PlatformDbContext db, ICurrentActor actor, IAuditTrail audit, ITenantContext tenantContext, TimeProvider clock)
{
    public async Task<PersonalData?> MineAsync(CancellationToken token)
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
        var coordinates = await (from item in db.UnitCoordinators.AsNoTracking()
                                 join place in db.CompanyUnits.AsNoTracking() on item.UnitId equals place.Id
                                 where item.UserId == userId
                                 orderby place.Name
                                 select place.Name).ToListAsync(token);
        var messages = await db.ChatMessages.AsNoTracking().Where(item => item.AuthorId == userId).OrderBy(item => item.Id)
            .Select(item => new PersonalMessage(item.SentAt, item.Body, item.RemovedAt != null)).ToListAsync(token);
        var comments = await db.VideoComments.AsNoTracking().Where(item => item.AuthorId == userId).OrderBy(item => item.Id)
            .Select(item => new PersonalComment(item.SentAt, item.VideoTitle, item.Body, item.RemovedAt != null)).ToListAsync(token);
        var help = (await (from message in db.HelpMessages.AsNoTracking()
                           join request in db.HelpRequests.AsNoTracking() on message.RequestId equals request.Id
                           where message.AuthorId == userId
                           orderby message.Id
                           select new { message.SentAt, request.Subject, message.Body }).ToListAsync(token))
            .Select(item => new PersonalHelp(item.SentAt, Help.HelpSubjects.NameOf(item.Subject), item.Body)).ToArray();
        var videos = await db.LearningProgress.AsNoTracking().CountAsync(item => item.ParticipantId == userId, token);
        var games = await db.LearningActivityOutcomes.AsNoTracking().CountAsync(item => item.ParticipantId == userId, token);
        var certificates = await db.ParticipationCertificates.AsNoTracking().CountAsync(item => item.ParticipantId == userId, token);
        await audit.WriteAsync(new AuditRecord(actor.UserId!, tenantContext.CurrentTenantId, "privacy.my_data.exported", "user", userId.ToString("D"), clock.GetUtcNow()), token);
        await db.SaveChangesAsync(token);
        return new PersonalData(
            clock.GetUtcNow(),
            company,
            new PersonalRegistration(user.DisplayName, user.EmployeeIdentifier, user.RegistrationNumber, user.Email, user.Phone, unit, sector, user.CreatedAt,
                coordinates.Count == 0 ? null : coordinates),
            await db.UserPictures.AsNoTracking().AnyAsync(item => item.UserId == userId, token),
            await db.ChatAcceptances.AsNoTracking().Where(item => item.UserId == userId).Select(item => (DateTimeOffset?)item.AcceptedAt).SingleOrDefaultAsync(token),
            new PersonalTrainings(videos, games, certificates),
            messages,
            comments,
            await Comments.VideoLikeService.OfPersonAsync(db, userId, token),
            help);
    }
}

/// <summary>Named in Portuguese because it is handed to the person as it is.</summary>
public sealed record PersonalData(DateTimeOffset GeradoEm, string? Empresa, PersonalRegistration Cadastro, bool FotoDePerfil,
    DateTimeOffset? AvisoDoChatConfirmadoEm, PersonalTrainings Treinamentos, IReadOnlyList<PersonalMessage> MensagensDoChat,
    IReadOnlyList<PersonalComment> ComentariosNosVideos, PersonalLikes CurtidasNosVideos, IReadOnlyList<PersonalHelp> PedidosDeAjuda);
public sealed record PersonalRegistration(string Nome, string Login, string? Matricula, string? Email, string? Telefone, string? Unidade, string? Setor, DateTimeOffset CriadoEm,
    IReadOnlyList<string>? Coordena = null);
public sealed record PersonalTrainings(int VideosComAndamento, int JogosEAtividades, int Certificados);
public sealed record PersonalMessage(DateTimeOffset EnviadaEm, string Texto, bool Removida);
public sealed record PersonalComment(DateTimeOffset EnviadoEm, string Video, string Texto, bool Removido);
/// <summary>What the person wrote asking for help, or answering who asked.</summary>
public sealed record PersonalHelp(DateTimeOffset EnviadoEm, string Assunto, string Texto);
public sealed record PersonalLikes(int Quantidade, IReadOnlyList<PersonalLikeComment> Comentarios);
public sealed record PersonalLikeComment(DateTimeOffset? EscritoEm, string? Texto);
