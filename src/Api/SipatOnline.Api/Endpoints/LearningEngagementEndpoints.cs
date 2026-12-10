using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application;
using SipatOnline.Infrastructure;
using SipatOnline.Infrastructure.Identity;
using SipatOnline.Infrastructure.Learning;
using SipatOnline.Learning.Application.Catalog;
using SipatOnline.BuildingBlocks.Application;
using Microsoft.EntityFrameworkCore;
using System.Text.Json;
using SipatOnline.Infrastructure.Tenancy;

namespace SipatOnline.Api.Endpoints;

public static class LearningEngagementEndpoints
{
    public static IEndpointRouteBuilder MapLearningEngagementEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var learning = endpoints.MapGroup("/api/learning").RequireAuthorization("ParticipateInLearning").WithTags("Learning activities");
        learning.MapGet("/tracks/{trackId:guid}/activities", async (Guid trackId, LearningEngagementService service, CancellationToken token) =>
        {
            var result = await service.GetActivitiesAsync(trackId, token);
            return result.IsSuccess ? Results.Ok(new
            {
                result.Value.RevisionId,
                Items = result.Value.Items.Select(item => new
                {
                    item.Id,
                    item.AfterVideoCount,
                    item.LessonId,
                    item.TimeMilliseconds,
                    item.Outcome,
                    Module = new
                    {
                        item.Module.Id,
                        item.Module.Title,
                        GameType = item.Module.GameType.ToString(),
                        item.Module.Questions,
                        item.Module.Content,
                        item.Module.CreatedAt,
                        item.Module.CountsForRanking,
                        Difficulty = item.Module.Difficulty.ToString(),
                        UsageCount = 0
                    }
                })
            }) : Problem(result.Error);
        });
        learning.MapPut("/tracks/{trackId:guid}/activities/{activityId}/outcome", async (
            Guid trackId, string activityId, ActivityOutcomeRequest request, HttpContext context,
            LearningEngagementService service, CancellationToken token) =>
        {
            var result = await service.SaveOutcomeAsync(trackId, activityId, request.Outcome, request.LessonId, token, request.Score ?? 0, request.Stars ?? 0,
                request.Answers?.Take(ActivityOutcomeRequest.MaximumAnswers).ToArray(), request.GameId);
            return result.IsSuccess ? Results.Ok(new { saved = true }) : Problem(result.Error);
        });
        // what the participant says of the game on its result screen: liked it, did not, or took it back
        learning.MapPut("/tracks/{trackId:guid}/activities/{activityId}/reaction", async (
            Guid trackId, string activityId, ActivityReactionRequest request, LearningEngagementService service, CancellationToken token) =>
        {
            var result = await service.SaveReactionAsync(trackId, activityId, request.Liked, token, request.GameId);
            return result.IsSuccess ? Results.Ok(new { saved = true }) : Problem(result.Error);
        });
        learning.MapGet("/certificates", async (LearningEngagementService service, CancellationToken token) =>
        {
            var result = await service.ListCertificatesAsync(token);
            return result.IsSuccess ? Results.Ok(result.Value.Select(item => new
            {
                item.SipatEventId,
                item.EventTitle,
                item.TotalCourses,
                item.CompletedCourses,
                item.IsEligible,
                item.HasCompanyLogo,
                Certificate = item.Certificate is null ? null : CertificateResponse(item.Certificate)
            })) : Problem(result.Error);
        });
        learning.MapPost("/sipats/{sipatId:guid}/certificate", async (Guid sipatId, HttpContext context,
            LearningEngagementService service, CancellationToken token) =>
        {
            var result = await service.IssueAsync(sipatId, token);
            return result.IsSuccess ? Results.Ok(CertificateResponse(result.Value)) : Problem(result.Error);
        });
        // the PDF saved in the archive (R2); one not saved yet is drawn on the spot
        endpoints.MapGet("/api/learning/certificates/{certificateId:guid}/pdf", async (
            Guid certificateId, bool? inline, HttpContext context, LearningEngagementService service, CertificateArchiver archiver,
            CancellationToken token) =>
        {
            var result = await service.FindCertificateAsync(certificateId, token);
            return result.IsSuccess ? await PdfAsync(context, archiver, result.Value, inline == true, token) : Problem(result.Error);
        }).RequireAuthorization();
        learning.MapGet("/tracks/{trackId:guid}/cover", async (Guid trackId, string? v, HttpContext context, IUseCase<SipatOnline.Learning.Application.Participation.AssignedTrackQuery, LearningExperience> service,
            PlatformDbContext db, ITenantContext tenant, CancellationToken token) =>
        {
            var access = await service.HandleAsync(new SipatOnline.Learning.Application.Participation.AssignedTrackQuery(trackId), token);
            if (!access.IsSuccess) return Problem(access.Error);
            // the address carries the version of the day (a new picture comes with a new one): the browser keeps it,
            // so the covers do not travel again on every visit. Without the version it is kept for an hour.
            context.Response.Headers.CacheControl = string.IsNullOrEmpty(v) ? "private, max-age=3600" : "private, max-age=31536000, immutable";
            var snapshot = await db.LearningContentSnapshots.AsNoTracking().SingleOrDefaultAsync(item =>
                item.TenantId == tenant.CurrentTenantId!.Value.Value &&
                db.LearningTracks.Any(track => track.Id == trackId && track.TenantId == item.TenantId && track.CurrentRevisionId == item.RevisionId), token);
            return snapshot?.CoverData is null || snapshot.CoverContentType is null
                ? Results.NotFound() : new LightPicture(snapshot.CoverData, snapshot.CoverContentType, LightPicture.CoverWidth);
        });
        // the cover of the training this day belongs to, as the company's "Conteúdos" shows it now (the day's own cover is
        // the one the training had when the day was delivered). Anyone with the day may see it; the address carries the
        // version, so each person fetches it once.
        learning.MapGet("/tracks/{trackId:guid}/training-cover", async (Guid trackId, string? v, HttpContext context,
            IUseCase<SipatOnline.Learning.Application.Participation.AssignedTrackQuery, LearningExperience> service, PlatformDbContext db, ITenantContext tenant, IPlatformCourseCatalogStore courses, CancellationToken token) =>
        {
            var access = await service.HandleAsync(new SipatOnline.Learning.Application.Participation.AssignedTrackQuery(trackId), token);
            if (!access.IsSuccess) return Problem(access.Error);
            var tenantId = tenant.CurrentTenantId!.Value.Value;
            var sipatId = access.Value.Track.SipatEventId;
            var courseId = await db.SipatEvents.AsNoTracking()
                .Where(sipat => sipat.TenantId == tenantId && sipat.Id == sipatId)
                .Select(sipat => (Guid?)sipat.CourseId)
                .SingleOrDefaultAsync(token);
            var cover = courseId is Guid id ? await courses.GetCoverAsync(id, token) : null;
            return cover is null ? Results.NotFound() : VersionedPicture.File(context, v, cover.Data, cover.ContentType);
        });
        var platform = endpoints.MapGroup("/api/platform/companies/{companyId:guid}/learning").RequireAuthorization("ManagePlatform");
        platform.MapGet("/certificate-logo", async (Guid companyId, LearningDistributionService service,
            PlatformDbContext db, CancellationToken token) =>
        {
            var access = await service.GetAsync(companyId, token);
            if (!access.IsSuccess) return Problem(access.Error);
            var configured = await db.Tenants.AnyAsync(item => item.Id == companyId && item.CertificateLogoData != null, token);
            return Results.Ok(new { configured });
        });
        platform.MapGet("/certificate-logo/image", async (Guid companyId, LearningDistributionService service,
            PlatformDbContext db, CancellationToken token) =>
        {
            var access = await service.GetAsync(companyId, token);
            if (!access.IsSuccess) return Problem(access.Error);
            var company = await db.Tenants.AsNoTracking().Where(item => item.Id == companyId)
                .Select(item => new { item.CertificateLogoData }).SingleAsync(token);
            return company.CertificateLogoData is null ? Results.NotFound() :
                Results.File(company.CertificateLogoData, "image/png");
        });
        platform.MapPut("/certificate-logo", async (Guid companyId, HttpContext context,
            LearningDistributionService service, PlatformDbContext db, ICurrentActor actor,
            ICompanyPlans plans,
            IAuditTrail audit, TimeProvider clock, ILoggerFactory logs, CancellationToken token) =>
        {
            var access = await service.GetAsync(companyId, token);
            if (!access.IsSuccess) return Problem(access.Error);
            if (!CompanyCapabilities.For(await plans.GetAsync(companyId, token)).CustomCertificate)
                return Results.Problem(statusCode: 403, title: "tenant.certificate.unavailable", detail: "O certificado personalizado não está disponível no plano desta empresa.");
            const int maximum = 256 * 1024;
            if (context.Request.ContentLength > maximum) return Results.Problem(statusCode: 413, detail: "A logo deve ter até 256 KB.");
            var buffer = new byte[maximum + 1];
            var length = await context.Request.Body.ReadAtLeastAsync(buffer, buffer.Length, false, token);
            if (length > maximum) return Results.Problem(statusCode: 413, detail: "A logo deve ter até 256 KB.");
            var data = buffer[..length];
            if (context.Request.ContentType != "image/png" || !PngLogoValidator.IsValid(data))
            {
                logs.CreateLogger(nameof(LearningEngagementEndpoints)).LogWarning("Invalid certificate logo rejected for company {CompanyId}", companyId);
                return Results.Problem(statusCode: 400, detail: "Envie uma imagem PNG válida, de até 256 KB e 2000 × 2000 pixels.");
            }
            var company = await db.Tenants.SingleAsync(item => item.Id == companyId, token);
            await using var transaction = await db.Database.BeginTransactionAsync(token);
            company.CertificateLogoData = data; company.CertificateLogoContentType = "image/png";
            await db.SaveChangesAsync(token);
            await audit.WriteAsync(new AuditRecord(actor.UserId!, new TenantId(companyId), "learning.certificate.logo.updated",
                "tenant", companyId.ToString("D"), clock.GetUtcNow()), token);
            await transaction.CommitAsync(token);
            return Results.Ok(new { configured = true });
        });
        platform.MapGet("", async (Guid companyId, LearningDistributionService service, CancellationToken token) =>
        {
            var result = await service.GetAsync(companyId, token);
            return result.IsSuccess ? Results.Ok(result.Value) : Problem(result.Error);
        });
        platform.MapPost("/sipats/{sipatId:guid}/courses/{courseId:guid}", async (
            Guid companyId, Guid sipatId, Guid courseId, HttpContext context,
            LearningDistributionService service, CancellationToken token) =>
        {
            var result = await service.DistributeAsync(companyId, sipatId, courseId, token);
            return result.IsSuccess ? Results.Ok(new { trackId = result.Value }) : Problem(result.Error);
        });
        platform.MapPost("/sipats/{sipatId:guid}/programs/{programId:guid}", async (
            Guid companyId, Guid sipatId, Guid programId, HttpContext context,
            LearningDistributionService service, CancellationToken token) =>
        {
            var result = await service.ApplyProgramAsync(companyId, sipatId, programId, token);
            return result.IsSuccess
                ? Results.Ok(new { days = result.Value.Days, created = result.Value.Created, updated = result.Value.Updated, kept = result.Value.Kept })
                : Problem(result.Error);
        });
        platform.MapGet("/participants/{participantId:guid}/outcomes", async (Guid companyId, Guid participantId,
            LearningDistributionService service, PlatformDbContext db, CancellationToken token) =>
        {
            var access = await service.GetAsync(companyId, token);
            return access.IsSuccess ? await OutcomesAsync(companyId, participantId, db, token) : Problem(access.Error);
        });
        platform.MapGet("/certificates/{certificateId:guid}/pdf", async (Guid companyId, Guid certificateId, bool? inline,
            HttpContext context, LearningDistributionService service, ILearningEngagementStore store, CertificateArchiver archiver,
            CancellationToken token) =>
        {
            var access = await service.GetAsync(companyId, token);
            if (!access.IsSuccess) return Problem(access.Error);
            var certificate = await store.FindCertificateAsync(companyId, Guid.Empty, certificateId, PeopleScope.Everyone, token);
            return certificate is null ? Results.NotFound() : await PdfAsync(context, archiver, certificate, inline == true, token);
        });
        endpoints.MapGet("/api/admin/learning/participants/{participantId:guid}/outcomes", async (
            Guid participantId, ITenantContext tenant, ICompanyReach companyReach, TrainingReach trainings, PlatformDbContext db, CancellationToken token) =>
        {
            if (tenant.CurrentTenantId is not { } tenantId) return Results.Forbid();
            var reach = await companyReach.CurrentAsync(token);
            // who is out of reach is as if they did not exist
            return await db.Users.Where(item => item.TenantId == tenantId.Value && item.Id == participantId).Within(reach.Narrow(PeopleScope.Everyone)).AnyAsync(token)
                ? await OutcomesAsync(tenantId.Value, participantId, db, token, await trainings.VisibleIdsAsync(tenantId.Value, token)) : Results.NotFound();
        })
            .RequireAuthorization("ManageUnits");
        endpoints.MapGet("/api/admin/learning/certificates", async (
            Guid? unitId, bool? unplaced, ITenantContext tenant, ICompanyReach companyReach, PlatformDbContext db, CancellationToken token) =>
            tenant.CurrentTenantId is { } tenantId
                ? Results.Ok(await CompanyCertificatesAsync(tenantId.Value, (await companyReach.CurrentAsync(token)).Narrow(PeopleScope.Asked(unitId, unplaced)), db, token))
                : Results.Forbid())
            .RequireAuthorization("ManageUnits");
        // the page "Certificados": one person per line, a page at a time, searched and counted in the database, so a
        // company of thousands sends 50 lines and not every certificate it ever gave
        endpoints.MapGet("/api/admin/learning/certificates/people", async (
            Guid? unitId, bool? unplaced, Guid? training, string? search, int? skip, ITenantContext tenant, ICompanyReach companyReach,
            PlatformDbContext db, CancellationToken token) =>
            tenant.CurrentTenantId is { } tenantId
                ? Results.Ok(await CertificatePeopleAsync(tenantId.Value, (await companyReach.CurrentAsync(token)).Narrow(PeopleScope.Asked(unitId, unplaced)),
                    training, search, Math.Max(0, skip ?? 0), db, token))
                : Results.Forbid())
            .RequireAuthorization("ManageUnits");
        endpoints.MapGet("/api/admin/learning/certificates/zip", async (
            Guid? unitId, bool? unplaced, Guid? training, string? search, ITenantContext tenant, ICompanyReach companyReach, PlatformDbContext db,
            ILearningEngagementStore store, CertificateArchiver archiver, CancellationToken token) =>
            tenant.CurrentTenantId is { } tenantId
                ? await CertificatesZipAsync(tenantId.Value, (await companyReach.CurrentAsync(token)).Narrow(PeopleScope.Asked(unitId, unplaced)), training, search, db, store, archiver, token)
                : Results.Forbid())
            .RequireAuthorization("ManageUnits");
        // one person's certificates, opened from their line; who is out of reach is as if they did not exist
        endpoints.MapGet("/api/admin/learning/certificates/people/{participantId:guid}", async (
            Guid participantId, Guid? training, ITenantContext tenant, ICompanyReach companyReach, PlatformDbContext db, CancellationToken token) =>
        {
            if (tenant.CurrentTenantId is not { } id) return Results.Forbid();
            var tenantId = id.Value;
            var reach = await companyReach.CurrentAsync(token);
            if (!await db.Users.Where(user => user.TenantId == tenantId && user.Id == participantId).Within(reach.Narrow(PeopleScope.Everyone)).AnyAsync(token))
                return Results.NotFound();
            return Results.Ok(await db.ParticipationCertificates.AsNoTracking()
                .Where(item => item.TenantId == tenantId && item.ParticipantId == participantId && (training == null || item.SipatEventId == training))
                .OrderByDescending(item => item.IssuedAt)
                .Select(item => new PersonCertificate(item.Id, item.SipatEventId, item.EventTitle, item.IssuedAt, item.IsDemonstration))
                .ToArrayAsync(token));
        })
            .RequireAuthorization("ManageUnits");
        return endpoints;
    }

    private const int CertificatePeoplePage = 50;

    /// <summary>
    /// A page of the people of the scope who have a certificate (of <paramref name="training"/>, when given), by name, with
    /// how many they have and the latest. The trainings to filter by come with the first page only.
    /// </summary>
    private static async Task<CertificatePeople> CertificatePeopleAsync(Guid tenantId, PeopleScope scope, Guid? training, string? search, int skip,
        PlatformDbContext db, CancellationToken token)
    {
        var all = db.ParticipationCertificates.AsNoTracking().Where(item => item.TenantId == tenantId);
        var reached = db.Users.AsNoTracking().Where(user => user.TenantId == tenantId).Within(scope);
        var (certificates, people) = CertificateFilter(tenantId, scope, training, search, db);

        var total = await people.CountAsync(token);
        var count = await certificates.CountAsync(item => people.Any(user => user.Id == item.ParticipantId), token);
        var rows = await people.OrderBy(user => user.DisplayName).ThenBy(user => user.Id).Skip(skip).Take(CertificatePeoplePage + 1)
            .Select(user => new CertificatePerson(user.Id, user.DisplayName, user.EmployeeIdentifier, user.RegistrationNumber, user.IsActive,
                db.CompanyUnits.Where(unit => unit.Id == user.UnitId).Select(unit => unit.Name).FirstOrDefault(),
                db.CompanySectors.Where(sector => sector.Id == user.SectorId).Select(sector => sector.Name).FirstOrDefault(),
                certificates.Count(item => item.ParticipantId == user.Id),
                certificates.Where(item => item.ParticipantId == user.Id).OrderByDescending(item => item.IssuedAt)
                    .Select(item => new PersonCertificate(item.Id, item.SipatEventId, item.EventTitle, item.IssuedAt, item.IsDemonstration)).First()))
            .ToListAsync(token);
        var trainings = skip > 0 ? null : await all.Where(item => reached.Any(user => user.Id == item.ParticipantId))
            .GroupBy(item => item.SipatEventId)
            .Select(group => new CertificateTraining(group.Key, group.OrderByDescending(item => item.IssuedAt).Select(item => item.EventTitle).First()))
            .ToArrayAsync(token);
        return new CertificatePeople(rows.Take(CertificatePeoplePage).ToArray(), total, count, rows.Count > CertificatePeoplePage,
            trainings?.OrderBy(item => item.Title, StringComparer.CurrentCulture).ToArray());
    }

    /// <summary>The certificates of a training (or all) and the people of the scope who have one, found by the search.</summary>
    private static (IQueryable<ParticipationCertificateEntity> Certificates, IQueryable<PlatformIdentityUser> People) CertificateFilter(Guid tenantId, PeopleScope scope,
        Guid? training, string? search, PlatformDbContext db)
    {
        var certificates = db.ParticipationCertificates.AsNoTracking().Where(item => item.TenantId == tenantId && (training == null || item.SipatEventId == training));
        var people = db.Users.AsNoTracking().Where(user => user.TenantId == tenantId).Within(scope).Where(user => certificates.Any(item => item.ParticipantId == user.Id));
        if (!string.IsNullOrWhiteSpace(search))
        {
            var pattern = $"%{search.Trim().Replace("\\", "\\\\", StringComparison.Ordinal).Replace("%", "\\%", StringComparison.Ordinal).Replace("_", "\\_", StringComparison.Ordinal)}%";
            people = people.Where(user => EF.Functions.ILike(user.DisplayName, pattern, "\\") || EF.Functions.ILike(user.EmployeeIdentifier, pattern, "\\")
                || (user.RegistrationNumber != null && EF.Functions.ILike(user.RegistrationNumber, pattern, "\\"))
                || db.CompanyUnits.Any(unit => unit.Id == user.UnitId && EF.Functions.ILike(unit.Name, pattern, "\\"))
                || db.CompanySectors.Any(sector => sector.Id == user.SectorId && EF.Functions.ILike(sector.Name, pattern, "\\")));
        }
        return (certificates, people);
    }

    /// <summary>"Baixar todos" of the page: at most this many PDFs in one file.</summary>
    private const int MaximumCertificatesInZip = 2000;

    /// <summary>
    /// Every certificate the page shows (the same place, training and search) in one .zip, one PDF per certificate, named
    /// by the person and the training, in a folder for each unit. Written to a temporary file first, so thousands of PDFs never sit in memory.
    /// </summary>
    private static async Task<IResult> CertificatesZipAsync(Guid tenantId, PeopleScope scope, Guid? training, string? search, PlatformDbContext db,
        ILearningEngagementStore store, CertificateArchiver archiver, CancellationToken token)
    {
        var (certificates, people) = CertificateFilter(tenantId, scope, training, search, db);
        var rows = await (from certificate in certificates
                          join user in people on certificate.ParticipantId equals user.Id
                          orderby user.DisplayName, certificate.IssuedAt
                          select new
                          {
                              certificate.Id,
                              user.DisplayName,
                              certificate.EventTitle,
                              Unit = db.CompanyUnits.Where(unit => unit.Id == user.UnitId).Select(unit => unit.Name).FirstOrDefault()
                          })
            .Take(MaximumCertificatesInZip + 1).ToListAsync(token);
        if (rows.Count == 0) return Results.NotFound();
        if (rows.Count > MaximumCertificatesInZip)
            return Results.Problem(statusCode: StatusCodes.Status400BadRequest,
                title: $"São mais de {MaximumCertificatesInZip} certificados. Escolha um treinamento ou uma unidade para baixar em partes.");

        var file = new FileStream(Path.GetTempFileName(), FileMode.Create, FileAccess.ReadWrite, FileShare.None, 81920, FileOptions.DeleteOnClose | FileOptions.Asynchronous);
        try
        {
            using (var zip = new System.IO.Compression.ZipArchive(file, System.IO.Compression.ZipArchiveMode.Create, leaveOpen: true))
            {
                var used = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                foreach (var row in rows)
                {
                    var certificate = await store.FindCertificateAsync(tenantId, Guid.Empty, row.Id, scope, token);
                    if (certificate is null) continue;
                    // one folder per unit, as the company is organized
                    var name = $"{FileName(row.Unit ?? "Sem unidade")}/{FileName($"{row.DisplayName} - {row.EventTitle}")}";
                    var entryName = used.Add(name) ? $"{name}.pdf" : $"{name} - {row.Id.ToString("N")[..8]}.pdf";
                    var entry = zip.CreateEntry(entryName, System.IO.Compression.CompressionLevel.Fastest);
                    await using var document = await archiver.OpenAsync(certificate, token);
                    await using var target = entry.Open();
                    await document.CopyToAsync(target, token);
                }
            }
            file.Position = 0;
            return Results.File(file, "application/zip", "certificados.zip");
        }
        catch
        {
            await file.DisposeAsync();
            throw;
        }
    }

    private static string FileName(string text)
    {
        var invalid = Path.GetInvalidFileNameChars();
        var clean = new string(text.Select(character => invalid.Contains(character) || character is '/' or '\\' or ':' ? '-' : character).ToArray()).Trim();
        return clean.Length > 120 ? clean[..120].Trim() : clean;
    }

    private sealed record PersonCertificate(Guid Id, Guid SipatEventId, string EventTitle, DateTimeOffset IssuedAt, bool IsDemonstration);

    /// <summary>One line of the page: the person, how many certificates they have and the latest.</summary>
    private sealed record CertificatePerson(Guid ParticipantId, string ParticipantName, string Login, string? RegistrationNumber, bool IsActive,
        string? UnitName, string? SectorName, int Count, PersonCertificate Latest);

    private sealed record CertificateTraining(Guid Id, string Title);

    /// <summary><paramref name="Total"/>: people found; <paramref name="Certificates"/>: their certificates; <paramref name="Trainings"/>:
    /// on the first page only.</summary>
    private sealed record CertificatePeople(CertificatePerson[] People, int Total, int Certificates, bool More, CertificateTraining[]? Trainings);

    /// <summary>
    /// A certificate's PDF, downloaded; with <paramref name="inline"/>, shown in the browser's own viewer (the pages open it
    /// in a new tab), keeping its name for when it is saved from there.
    /// </summary>
    private static async Task<IResult> PdfAsync(HttpContext context, CertificateArchiver archiver,
        ParticipationCertificate certificate, bool inline, CancellationToken token)
    {
        var name = $"certificado-sipat-{certificate.Id:N}.pdf";
        var document = await archiver.OpenAsync(certificate, token);
        if (!inline) return Results.File(document, "application/pdf", name);
        context.Response.Headers.ContentDisposition = $"inline; filename=\"{name}\"";
        return Results.File(document, "application/pdf");
    }

    /// <summary>
    /// Every certificate the company's people were given, with where each person is now (unit and sector): the page puts
    /// them in the tree unit / sector / person, the same tree they are kept in. Only of the people of the scope.
    /// </summary>
    private static async Task<CompanyCertificate[]> CompanyCertificatesAsync(Guid tenantId, PeopleScope scope, PlatformDbContext db, CancellationToken token) =>
        await (
            from certificate in db.ParticipationCertificates.AsNoTracking()
            where certificate.TenantId == tenantId
            join user in db.Users.AsNoTracking().Where(person => person.TenantId == tenantId).Within(scope) on certificate.ParticipantId equals user.Id
            join unit in db.CompanyUnits.AsNoTracking() on user.UnitId equals (Guid?)unit.Id into units
            from unit in units.DefaultIfEmpty()
            join sector in db.CompanySectors.AsNoTracking() on user.SectorId equals (Guid?)sector.Id into sectors
            from sector in sectors.DefaultIfEmpty()
            select new CompanyCertificate(certificate.Id, user.Id, user.DisplayName, user.EmployeeIdentifier,
                user.RegistrationNumber, user.IsActive, user.UnitId, unit == null ? null : unit.Name, user.SectorId,
                sector == null ? null : sector.Name, certificate.SipatEventId, certificate.EventTitle, certificate.IssuedAt,
                certificate.IsDemonstration, certificate.ArchiveKey != null)).ToArrayAsync(token);

    /// <summary>One line of the company's certificates; <paramref name="SipatEventId"/>: the training it is for (the
    /// overview filters by it); <paramref name="Saved"/>: its PDF is already in the archive.</summary>
    private sealed record CompanyCertificate(Guid Id, Guid ParticipantId, string ParticipantName, string Login,
        string? RegistrationNumber, bool IsActive, Guid? UnitId, string? UnitName, Guid? SectorId, string? SectorName,
        Guid SipatEventId, string EventTitle, DateTimeOffset IssuedAt, bool IsDemonstration, bool Saved);

    /// <param name="trainings">Only the activities of these trainings count; null is every one. The certificates go with the person.</param>
    private static async Task<IResult> OutcomesAsync(Guid tenantId, Guid participantId, PlatformDbContext db, CancellationToken token, IReadOnlySet<Guid>? trainings = null)
    {
        if (!await db.Users.AnyAsync(item => item.TenantId == tenantId && item.Id == participantId, token)) return Results.NotFound();
        var seen = trainings?.ToArray();
        var outcomes = await db.LearningActivityOutcomes.AsNoTracking()
            .Where(item => item.TenantId == tenantId && item.ParticipantId == participantId && (seen == null ||
                db.LearningTrackRevisions.Any(revision => revision.Id == item.RevisionId &&
                    db.LearningTracks.Any(track => track.Id == revision.TrackId && seen.Contains(track.SipatEventId))))).ToArrayAsync(token);
        var certificates = await db.ParticipationCertificates.AsNoTracking()
            .Where(item => item.TenantId == tenantId && item.ParticipantId == participantId).ToArrayAsync(token);
        return Results.Ok(new
        {
            CompletedActivities = outcomes.Count(item => item.Outcome == "completed"),
            SkippedActivities = outcomes.Count(item => item.Outcome == "skipped"),
            Certificates = certificates.Select(item => JsonSerializer.Deserialize<ParticipationCertificate>(item.SnapshotJson,
                new JsonSerializerOptions(JsonSerializerDefaults.Web)) ?? throw new InvalidOperationException("Invalid certificate snapshot."))
                .Select(item => new { item.Id, item.EventTitle, item.IssuedAt, item.IsDemonstration })
        });
    }

    internal static IResult Problem(DomainError error) => Results.Problem(
        statusCode: error.Code.EndsWith("_not_found", StringComparison.Ordinal) ? 404 :
            error.Code.EndsWith("forbidden", StringComparison.Ordinal) ? 403 :
            error.Code is "learning.certificate_pending" or "learning.certificate_logo_pending" or "learning.certificate_busy"
                or "learning.activity.stale" or DayOpening.ClosedCode ? 409 : 400,
        title: error.Code, detail: error.Message, extensions: new Dictionary<string, object?> { ["code"] = error.Code });


    private static object CertificateResponse(ParticipationCertificate certificate) => new
    {
        certificate.Id,
        certificate.ParticipantName,
        certificate.CompanyName,
        certificate.EventTitle,
        certificate.StartsAt,
        certificate.EndsAt,
        certificate.DurationMilliseconds,
        certificate.IssuedAt,
        certificate.IsDemonstration
    };

}

/// <summary>
/// An answer to a game; <paramref name="LessonId"/> is the video a game in the middle of a video was shown in (optional);
/// <paramref name="Score"/> and <paramref name="Stars"/>: what the game gave; <paramref name="Answers"/>: each question as it was answered.
/// <paramref name="GameId"/>: the game the page showed (optional), so the answer is kept for it even when the day changed meanwhile.
/// </summary>
public sealed record ActivityOutcomeRequest(string Outcome, Guid? LessonId = null, int? Score = null, int? Stars = null,
    IReadOnlyList<GameAnswer>? Answers = null, Guid? GameId = null)
{
    /// <summary>More than any game asks: a longer list is cut.</summary>
    public const int MaximumAnswers = 60;
}

public sealed record ActivityReactionRequest(bool? Liked, Guid? GameId = null);
