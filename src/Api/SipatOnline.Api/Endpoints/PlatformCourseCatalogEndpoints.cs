using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Infrastructure.Learning;
using SipatOnline.Learning.Application.Catalog;
using SipatOnline.Learning.Domain.Games;
using SipatOnline.Learning.Domain.Programs;
using SipatOnline.Learning.Endpoints.Categories;
using SipatOnline.Learning.Endpoints.Programs;
using SipatOnline.Learning.Endpoints.Subjects;
using SipatOnline.Learning.Endpoints.Videos;

namespace SipatOnline.Api.Endpoints;

public static partial class PlatformCourseCatalogEndpoints
{
    public static IEndpointRouteBuilder MapPlatformCourseCatalogEndpoints(
        this IEndpointRouteBuilder endpoints)
    {
        var catalog = endpoints.MapGroup("/api/platform/catalog")
            .WithTags("Platform course catalog")
            .RequireAuthorization("ManagePlatform");

        catalog.MapGet("/courses", async (
            PlatformCourses courses,
            CancellationToken cancellationToken) =>
        {
            var result = await courses.ListAsync(cancellationToken);
            return result.IsSuccess
                ? Results.Ok(result.Value.Select(ToResponse).ToArray())
                : ToProblem(result.Error);
        })
        .WithName("ListPlatformCourses");

        catalog.MapPost("/courses", async (
            CreatePlatformCourseRequest request,
            HttpContext context,
            PlatformCourses courses,
            CancellationToken cancellationToken) =>
        {
            var result = await courses.CreateAsync(
                request.Title,
                request.Description,
                request.GamificationEnabled,
                cancellationToken);
            return result.IsSuccess
                ? Results.Created(
                    $"/api/platform/catalog/courses/{result.Value.Id:D}",
                    ToResponse(result.Value))
                : ToProblem(result.Error);
        })
        .WithName("CreatePlatformCourse");

        catalog.MapPut("/courses/{courseId:guid}", async (
            Guid courseId,
            UpdatePlatformCourseRequest request,
            HttpContext context,
            SipatOnline.BuildingBlocks.Application.IUseCase<UpdateCourseDetailsCommand, PlatformCourse> update,
            CancellationToken cancellationToken) =>
        {
            if (!Enum.TryParse<PlatformCourseStatus>(request.Status, true, out var status) ||
                !Enum.IsDefined(status))
            {
                return ToProblem(new DomainError(
                    "learning.platform_course.status_invalid",
                    "O status do curso é inválido."));
            }

            GamificationGameType? gameType = null;
            if (!string.IsNullOrWhiteSpace(request.GameType))
            {
                if (!Enum.TryParse<GamificationGameType>(request.GameType, true, out var parsedType) ||
                    !Enum.IsDefined(parsedType))
                {
                    return ToProblem(new DomainError(
                        "learning.platform_course.game_type_invalid",
                        "O tipo de jogo informado é inválido."));
                }

                gameType = parsedType;
            }

            // the training of a company carries the same name, changed in the same transaction
            var result = await update.HandleAsync(
                new UpdateCourseDetailsCommand(courseId, request.Title, request.Description, status, request.GamificationEnabled, gameType),
                cancellationToken);
            return result.IsSuccess ? Results.Ok(ToResponse(result.Value)) : ToProblem(result.Error);
        })
        .WithName("UpdatePlatformCourse");

        catalog.MapDelete("/courses/{courseId:guid}", async (
            Guid courseId,
            HttpContext context,
            PlatformCourses courses,
            SipatOnline.Infrastructure.PlatformDbContext db,
            CancellationToken cancellationToken) =>
        {
            // a company's training is its content: it leaves only with the training, from the company's own list
            if (await db.PlatformCourses.AnyAsync(course => course.Id == courseId && course.TenantId != null, cancellationToken))
                return Denied(StatusCodes.Status409Conflict, "learning.platform_course.company_training", "Este treinamento é de uma empresa. Cancele-o na tela de treinamentos da empresa.");
            var result = await courses.DeleteAsync(courseId, cancellationToken);
            return result.IsSuccess ? Results.NoContent() : ToProblem(result.Error);
        })
        .WithName("DeletePlatformCourse");

        // the week copies of the SIPATs (trainings opened from a company's planner): Conteúdo hides them, the editor says whose week it is
        catalog.MapGet("/sipat-weeks", async (SipatOnline.BuildingBlocks.Application.IUseCase<SipatOnline.Learning.Application.Programs.SipatWeeksQuery, IReadOnlyList<SipatOnline.Learning.Application.Programs.SipatWeekInfo>> weeks, CancellationToken cancellationToken) =>
            Results.Ok((await weeks.HandleAsync(new SipatOnline.Learning.Application.Programs.SipatWeeksQuery(), cancellationToken)).Value))
        .WithName("ListSipatWeeks");

        // a model offered whole as a ready SIPAT: what a Bronze company picks its training from
        catalog.MapPut("/courses/{courseId:guid}/ready-sipat", async (
            Guid courseId, SetReadySipatRequest request, SipatOnline.Infrastructure.PlatformDbContext db, CancellationToken cancellationToken) =>
        {
            var course = await db.PlatformCourses.SingleOrDefaultAsync(item => item.Id == courseId, cancellationToken);
            if (course is null) return Results.NotFound();
            if (course.TenantId is not null)
                return Denied(StatusCodes.Status409Conflict, "learning.platform_course.company_training", "Só um modelo do Conteúdo pode ser oferecido como SIPAT pronta.");
            course.IsReadySipat = request.Ready;
            await db.SaveChangesAsync(cancellationToken);
            return Results.NoContent();
        })
        .WithName("SetPlatformCourseReadySipat");

        catalog.MapPost("/courses/{courseId:guid}/duplicate", async (
            Guid courseId,
            HttpContext context,
            PlatformCourses courses,
            CancellationToken cancellationToken) =>
        {
            var result = await courses.DuplicateAsync(courseId, cancellationToken);
            return result.IsSuccess
                ? Results.Created(
                    $"/api/platform/catalog/courses/{result.Value.Id:D}",
                    ToResponse(result.Value))
                : ToProblem(result.Error);
        })
        .WithName("DuplicatePlatformCourse");

        catalog.MapPut("/courses/{courseId:guid}/videos", async (
            Guid courseId,
            SetPlatformCourseVideosRequest request,
            HttpContext context,
            CourseStructure structure,
            CancellationToken cancellationToken) =>
        {
            var result = await structure.SetVideosAsync(courseId, request.VideoIds, cancellationToken);
            return result.IsSuccess ? Results.Ok(ToResponse(result.Value)) : ToProblem(result.Error);
        })
        .WithName("SetPlatformCourseVideos");

        catalog.MapPut("/courses/{courseId:guid}/structure", async (
            Guid courseId,
            SetPlatformCourseStructureRequest request,
            HttpContext context,
            CourseStructure structure,
            CancellationToken cancellationToken) =>
        {
            var lessons = request.Lessons?
                .Select(item => new CourseLessonDraft(
                    item.Id,
                    item.Title ?? string.Empty,
                    item.Description,
                    (item.Videos ?? []).Select(video => new CourseLessonVideoDraft(video.VideoId, video.Title)).ToArray()))
                .ToArray();
            var result = await structure.SetStructureAsync(courseId, lessons, cancellationToken);
            return result.IsSuccess ? Results.Ok(ToResponse(result.Value)) : ToProblem(result.Error);
        })
        .WithName("SetPlatformCourseStructure");

        catalog.MapPut("/courses/{courseId:guid}/cover", async (
            Guid courseId,
            HttpContext context,
            CourseCovers covers,
            CancellationToken cancellationToken) =>
        {
            var form = await context.Request.ReadFormAsync(cancellationToken);
            var file = form.Files.GetFile("cover");
            if (file is null)
            {
                return Results.Problem(
                    statusCode: StatusCodes.Status400BadRequest,
                    title: "Selecione uma foto para o curso.");
            }

            await using var stream = file.OpenReadStream();
            var result = await covers.SetAsync(
                courseId, file.ContentType, stream, file.Length, cancellationToken);
            return result.IsSuccess ? Results.Ok(ToResponse(result.Value)) : ToProblem(result.Error);
        })
        .WithMetadata(new RequestSizeLimitAttribute(CoverImageRules.MaximumSizeBytes + 1_048_576))
        .WithMetadata(new RequestFormLimitsAttribute
        {
            MultipartBodyLengthLimit = CoverImageRules.MaximumSizeBytes + 1_048_576
        })
        .WithName("SetPlatformCourseCover");

        catalog.MapDelete("/courses/{courseId:guid}/cover", async (
            Guid courseId,
            HttpContext context,
            CourseCovers covers,
            CancellationToken cancellationToken) =>
        {
            var result = await covers.RemoveAsync(courseId, cancellationToken);
            return result.IsSuccess ? Results.Ok(ToResponse(result.Value)) : ToProblem(result.Error);
        })
        .WithName("RemovePlatformCourseCover");

        catalog.MapGet("/courses/{courseId:guid}/cover", async (
            Guid courseId,
            string? v,
            HttpContext context,
            CourseCovers covers,
            CancellationToken cancellationToken) =>
        {
            var result = await covers.GetAsync(courseId, cancellationToken);
            return result.IsSuccess
                ? VersionedPicture.File(context, v, result.Value.Data, result.Value.ContentType)
                : ToProblem(result.Error);
        })
        .WithName("GetPlatformCourseCover");

        catalog.MapGet("/modules", async (
            SipatOnline.BuildingBlocks.Application.IUseCase<ListGameModulesQuery, IReadOnlyList<LibraryGameModule>> listGames,
            SipatOnline.Infrastructure.PlatformDbContext db,
            CancellationToken cancellationToken) =>
        {
            var result = await listGames.HandleAsync(new ListGameModulesQuery(), cancellationToken);
            if (!result.IsSuccess) return ToProblem(result.Error);
            // the operation sees every game, the companies' own too, and whose each is
            var owners = result.Value.Select(item => item.Module.TenantId).OfType<Guid>().Distinct().ToArray();
            var names = owners.Length == 0
                ? new Dictionary<Guid, string>()
                : await db.Tenants.AsNoTracking().Where(tenant => owners.Contains(tenant.Id)).ToDictionaryAsync(tenant => tenant.Id, tenant => tenant.Name, cancellationToken);
            return Results.Ok(result.Value.Select(item => ToResponse(item.Module, item.UsageCount) with
            {
                CompanyName = item.Module.TenantId is { } owner ? names.GetValueOrDefault(owner) : null,
            }).ToArray());
        })
        .WithName("ListGameModules");

        catalog.MapPost("/modules", async (
            SaveGameModuleRequest request,
            HttpContext context,
            SipatOnline.BuildingBlocks.Application.IUseCase<CreateGameModuleCommand, GameModule> createGame,
            CancellationToken cancellationToken) =>
        {
            if (!TryParseGameType(request.GameType, out var gameType))
            {
                return ToProblem(GameTypeInvalid);
            }

            var result = await createGame.HandleAsync(new CreateGameModuleCommand(new GameDefinition(request.Title, gameType, ToQuestions(request.Questions), request.Content), CountsForRanking: request.CountsForRanking ?? false, Difficulty: request.Level ?? GameDifficulty.Medium), cancellationToken);
            return result.IsSuccess
                ? Results.Created($"/api/platform/catalog/modules/{result.Value.Id:D}", ToResponse(result.Value, 0))
                : ToProblem(result.Error);
        })
        .WithName("CreateGameModule");

        catalog.MapPut("/modules/{moduleId:guid}", async (
            Guid moduleId,
            SaveGameModuleRequest request,
            HttpContext context,
            SipatOnline.BuildingBlocks.Application.IUseCase<UpdateGameModuleCommand, GameModule> updateGame,
            CancellationToken cancellationToken) =>
        {
            if (!TryParseGameType(request.GameType, out var gameType))
            {
                return ToProblem(GameTypeInvalid);
            }

            var result = await updateGame.HandleAsync(new UpdateGameModuleCommand(moduleId, new GameDefinition(request.Title, gameType, ToQuestions(request.Questions), request.Content), request.CountsForRanking, request.Level), cancellationToken);
            return result.IsSuccess ? Results.Ok(ToResponse(result.Value, 0)) : ToProblem(result.Error);
        })
        .WithName("UpdateGameModule");

        // many games at once: they count for the ranking, or stop counting
        catalog.MapPut("/modules/ranking", async (
            SetGamesRankingRequest request,
            SipatOnline.BuildingBlocks.Application.IUseCase<MarkGamesForRankingCommand, int> markGames,
            CancellationToken cancellationToken) =>
        {
            var result = await markGames.HandleAsync(new MarkGamesForRankingCommand(request.Ids, request.Counts), cancellationToken);
            return result.IsSuccess ? Results.Ok(new { changed = result.Value }) : ToProblem(result.Error);
        })
        .WithName("SetGamesRanking");

        catalog.MapDelete("/modules/{moduleId:guid}", async (
            Guid moduleId,
            HttpContext context,
            SipatOnline.BuildingBlocks.Application.IUseCase<DeleteGameModuleCommand, bool> deleteGame,
            CancellationToken cancellationToken) =>
        {
            var result = await deleteGame.HandleAsync(new DeleteGameModuleCommand(moduleId), cancellationToken);
            return result.IsSuccess ? Results.NoContent() : ToProblem(result.Error);
        })
        .WithName("DeleteGameModule");

        catalog.MapGet("/programs", async (
            SipatProgramService programService,
            CancellationToken cancellationToken) =>
        {
            var result = await programService.ListAsync(cancellationToken);
            return result.IsSuccess ? Results.Ok(result.Value.Select(ToProgramResponse).ToArray()) : ToProblem(result.Error);
        })
        .WithName("ListSipatPrograms");

        catalog.MapPost("/programs", async (
            SaveProgramRequest request,
            HttpContext context,
            SipatProgramService programService,
            CancellationToken cancellationToken) =>
        {
            var result = await programService.CreateAsync(request.Title, ToProgramDays(request.Days), cancellationToken);
            return result.IsSuccess
                ? Results.Created($"/api/platform/catalog/programs/{result.Value.Id:D}", ToProgramResponse(result.Value))
                : ToProblem(result.Error);
        })
        .WithName("CreateSipatProgram");

        catalog.MapPut("/programs/{programId:guid}", async (
            Guid programId,
            SaveProgramRequest request,
            HttpContext context,
            SipatProgramService programService,
            CancellationToken cancellationToken) =>
        {
            var result = await programService.UpdateAsync(programId, request.Title, ToProgramDays(request.Days), cancellationToken);
            return result.IsSuccess ? Results.Ok(ToProgramResponse(result.Value)) : ToProblem(result.Error);
        })
        .WithName("UpdateSipatProgram");

        catalog.MapDelete("/programs/{programId:guid}", async (
            Guid programId,
            HttpContext context,
            SipatProgramService programService,
            CancellationToken cancellationToken) =>
        {
            var result = await programService.DeleteAsync(programId, cancellationToken);
            return result.IsSuccess ? Results.NoContent() : ToProblem(result.Error);
        })
        .WithName("DeleteSipatProgram");

        catalog.MapPut("/courses/{courseId:guid}/modules", async (
            Guid courseId,
            SetCourseModulesRequest request,
            HttpContext context,
            SipatOnline.BuildingBlocks.Application.IUseCase<PlaceCourseGamesCommand, PlatformCourse> placeGames,
            CancellationToken cancellationToken) =>
        {
            var result = await placeGames.HandleAsync(new PlaceCourseGamesCommand(courseId, request.Items?.Select(item => new CourseModulePlacement(item.ModuleId, item.AfterVideoCount)).ToArray()), cancellationToken);
            return result.IsSuccess ? Results.Ok(ToResponse(result.Value)) : ToProblem(result.Error);
        })
        .WithName("SetCourseModules");

        // the games in the middle of a video belong to the training: the same video elsewhere keeps its own
        catalog.MapPut("/courses/{courseId:guid}/videos/{videoId:guid}/checkpoints", async (
            Guid courseId,
            Guid videoId,
            SetVideoCheckpointsRequest request,
            HttpContext context,
            SipatOnline.BuildingBlocks.Application.IUseCase<PlaceVideoCheckpointsCommand, PlatformCourseVideo> placeCheckpoints,
            CancellationToken cancellationToken) =>
        {
            var result = await placeCheckpoints.HandleAsync(new PlaceVideoCheckpointsCommand(courseId, videoId, request.Items?.Select(item => new VideoCheckpoint(item.TimeMilliseconds, item.ModuleId)).ToArray()), cancellationToken);
            return result.IsSuccess ? Results.Ok(PlatformCourseVideoResponse.From(result.Value)) : ToProblem(result.Error);
        })
        .WithName("SetVideoCheckpoints");
        return endpoints;
    }

    /// <summary>Which assuntos each plan can use, for the operator: everything is available unless taken out.</summary>
    public static IEndpointRouteBuilder MapPlanSubjectEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/api/platform/catalog/plan-subjects")
            .WithTags("Plan subjects")
            .RequireAuthorization("ManagePlatform");

        group.MapGet("/", async (
            ICourseReads courses,
            SipatOnline.Infrastructure.Tenancy.TenantPlanService plans,
            CancellationToken cancellationToken) =>
        {
            var owners = await plans.CompanySubjectsAsync(cancellationToken);
            var published = (await courses.ListAsync(cancellationToken))
                .Where(course => course.Status == PlatformCourseStatus.Published && course.Videos.Count > 0)
                .Select(course => new PlanSubjectCourse(course.Id, course.Title, course.Description, course.Videos.Count, course.CategoryId, owners.TryGetValue(course.Id, out var owner) ? owner : null))
                .ToArray();
            var excluded = new Dictionary<string, IReadOnlyList<Guid>>();
            foreach (var plan in Enum.GetValues<CompanyPlan>())
            {
                excluded[plan.ToString()] = (await plans.ExcludedSubjectsAsync(plan, cancellationToken)).ToArray();
            }

            return Results.Ok(new PlanSubjectsResponse(published, excluded));
        })
        .WithName("GetPlanSubjects");

        group.MapPut("/{plan}", async (
            string plan,
            SetPlanSubjectsRequest request,
            HttpContext context,
            SipatOnline.Infrastructure.Tenancy.TenantPlanService plans,
            CancellationToken cancellationToken) =>
        {
            if (!PlanCatalog.TryParse(plan, out var parsed))
            {
                return Results.Problem(statusCode: 400, title: "tenant.plan.invalid", detail: $"Escolha um plano válido: {PlanCatalog.Names}.");
            }

            var result = await plans.SetExcludedSubjectsAsync(parsed, request.ExcludedCourseIds ?? [], cancellationToken);
            return result.IsSuccess
                ? Results.NoContent()
                : Results.Problem(statusCode: 403, title: result.Error.Code, detail: result.Error.Message);
        })
        .WithName("SetPlanSubjects");

        // an assunto with a company's internal videos: only that company sees it, and only on Diamante
        group.MapPut("/courses/{courseId:guid}/company", async (
            Guid courseId,
            SetSubjectCompanyRequest request,
            SipatOnline.Infrastructure.Tenancy.TenantPlanService plans,
            CancellationToken cancellationToken) =>
        {
            var result = await plans.SetSubjectCompanyAsync(courseId, request.CompanyId, cancellationToken);
            return result.IsSuccess
                ? Results.NoContent()
                : Results.Problem(statusCode: result.Error.Code.EndsWith("not_found", StringComparison.Ordinal) ? 404 : 403, title: result.Error.Code, detail: result.Error.Message);
        })
        .WithName("SetSubjectCompany");

        return endpoints;
    }

    /// <summary>The catalog as the company's administrator sees it: what a day of a SIPAT can be made of, read only.</summary>
    public static IEndpointRouteBuilder MapSipatCatalogEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/api/admin/sipat-catalog")
            .WithTags("SIPAT catalog")
            .RequireAuthorization("ManageUnits");

        group.MapGet("/", async (
            SipatOnline.BuildingBlocks.Application.IUseCase<CompanyCatalogQuery, CompanyCatalog> companyCatalog,
            SipatOnline.Infrastructure.PlatformDbContext db,
            SipatOnline.BuildingBlocks.Application.ICompanyReach companyReach,
            SipatOnline.BuildingBlocks.Application.ICurrentActor actor,
            CancellationToken cancellationToken) =>
        {
            var reach = await companyReach.CurrentAsync(cancellationToken);
            // what the plan allows, read already filtered (GetCompanyCatalog)
            var catalog = (await companyCatalog.HandleAsync(new CompanyCatalogQuery(), cancellationToken)).Value;
            var themes = catalog.Themes
                .Select(course => ToResponse(course) with
                {
                    CoverUrl = course.CoverContentType is null
                        ? null
                        : $"/api/admin/sipat-catalog/courses/{course.Id:D}/cover?v={course.CoverUpdatedAt?.ToUnixTimeMilliseconds()}"
                })
                .ToArray();
            var videos = catalog.Videos.Select(PlatformLibraryVideoResponse.From).ToArray();
            var games = catalog.Games
                .Select(item => ToResponse(item.Module, item.UsageCount) with { CanChange = MayChange(reach, actor, item.Module) }).ToArray();
            var categories = await db.CourseCategories.AsNoTracking().OrderBy(item => item.Position).ThenBy(item => item.Name)
                .Select(item => new CourseCategoryResponse(item.Id, item.Name, 0)).ToArrayAsync(cancellationToken);
            var subjects = await db.VideoSubjects.AsNoTracking().OrderBy(item => item.Name)
                .Select(item => new VideoSubjectResponse(item.Id, item.Name)).ToArrayAsync(cancellationToken);
            return Results.Ok(new SipatCatalogResponse(themes, videos, games, categories, subjects, await VideoSubjectMapAsync(db, cancellationToken)));
        })
        .WithName("GetSipatCatalog");

        group.MapGet("/courses/{courseId:guid}/cover", async (
            Guid courseId,
            string? v,
            HttpContext context,
            ICourseCoverStore covers,
            SipatOnline.Infrastructure.Learning.TrainingReach trainings,
            SipatOnline.Infrastructure.PlatformDbContext db,
            SipatOnline.BuildingBlocks.Application.ITenantContext tenantContext,
            CancellationToken cancellationToken) =>
        {
            // the content of a training is its company's, and in it of who sees that training; the rest is the operation's library
            var training = db.SipatEvents.AsNoTracking().Where(sipat => sipat.CourseId == courseId);
            if (await training.AnyAsync(cancellationToken))
            {
                var company = tenantContext.CurrentTenantId?.Value;
                if (!await (await trainings.VisibleAsync(training.Where(sipat => sipat.TenantId == company), cancellationToken)).AnyAsync(cancellationToken))
                {
                    return Results.NotFound();
                }
            }

            var cover = await covers.FindAsync(courseId, cancellationToken);
            return cover is null ? Results.NotFound() : VersionedPicture.File(context, v, cover.Data, cover.ContentType);
        })
        .WithName("GetSipatCatalogCover");

        return endpoints;
    }

    private static PlatformCourseResponse ToResponse(PlatformCourse course) =>
        new(
            course.Id,
            course.Title,
            course.Description,
            course.CreatedAt,
            course.Status.ToString(),
            course.GamificationEnabled,
            course.Videos.Select(PlatformCourseVideoResponse.From).ToArray(),
            course.GameType.ToString(),
            course.Modules.Select(item => new CourseModulePlacementDto(item.ModuleId, item.AfterVideoCount)).ToArray(),
            course.CoverContentType is null
                ? null
                : $"/api/platform/catalog/courses/{course.Id:D}/cover?v={course.CoverUpdatedAt?.ToUnixTimeMilliseconds()}",
            (course.Lessons ?? [])
                .Select(lesson => new PlatformCourseLessonDto(lesson.Id, lesson.Title, lesson.Description, lesson.VideoIds))
                .ToArray(),
            course.CategoryId,
            course.TenantId,
            course.IsReadySipat,
            course.OpensByDay);

    private static readonly DomainError GameTypeInvalid = new(
        "learning.platform_course.game_type_invalid",
        "O tipo de jogo informado é inválido.");

    private static bool TryParseGameType(string? value, out GamificationGameType gameType) =>
        Enum.TryParse(value, true, out gameType) && Enum.IsDefined(gameType);

    private static IReadOnlyList<GameQuestion>? ToQuestions(IReadOnlyList<GameQuestionDto>? questions) =>
        questions?.Select(item => new GameQuestion(item.Text ?? string.Empty, item.Options ?? [], item.CorrectIndex)).ToArray();

    private static ProgramResponse ToProgramResponse(SipatProgram program) =>
        new(program.Id, program.Title, program.Days.Select(day => new ProgramDayDto(day.Id, day.Title, day.Date, day.Subject, day.VideoIds, day.GameIds)).ToArray(), program.CreatedAt);

    private static IReadOnlyList<ProgramDay>? ToProgramDays(IReadOnlyList<ProgramDayDto>? days) =>
        days?.Select(day => new ProgramDay(day.Id ?? Guid.Empty, day.Title ?? string.Empty, day.Date, day.Subject, day.VideoIds ?? [], day.GameIds ?? [])).ToArray();

    /// <summary>The company's games are the administration's to change; a coordinator changes the ones they made.</summary>
    private static bool MayChange(SipatOnline.BuildingBlocks.Application.CompanyReach reach, SipatOnline.BuildingBlocks.Application.ICurrentActor actor, GameModule module) =>
        reach.WholeCompany || (module.CreatedBy is { } author && Guid.TryParse(actor.UserId, out var me) && author == me);

    private static GameModuleResponse ToResponse(GameModule module, int usageCount) =>
        new(
            module.Id,
            module.Title,
            module.GameType.ToString(),
            module.Questions.Select(item => new GameQuestionDto(item.Text, item.Options, item.CorrectIndex)).ToArray(),
            module.CreatedAt,
            usageCount,
            module.Content,
            module.TenantId,
            CountsForRanking: module.CountsForRanking,
            Difficulty: module.Difficulty.ToString());

    private static async Task<VideoSubjectsResponse[]> VideoSubjectMapAsync(SipatOnline.Infrastructure.PlatformDbContext db, CancellationToken cancellationToken)
    {
        var links = await db.VideoSubjectLinks.AsNoTracking().ToListAsync(cancellationToken);
        return links.GroupBy(link => link.VideoId)
            .Select(group => new VideoSubjectsResponse(group.Key, group.Select(link => link.SubjectId).ToArray())).ToArray();
    }

    private static IResult ToProblem(DomainError error) => ErrorResults.Problem(error);
}

public sealed record SetReadySipatRequest(bool Ready);

public sealed record CreatePlatformCourseRequest(
    string? Title,
    string? Description,
    bool GamificationEnabled = false);

public sealed record UpdatePlatformCourseRequest(
    string? Title,
    string? Description,
    string? Status,
    bool GamificationEnabled,
    string? GameType = null);

public sealed record SetPlatformCourseVideosRequest(IReadOnlyList<Guid>? VideoIds);

public sealed record PlanSubjectsResponse(IReadOnlyList<PlanSubjectCourse> Courses, IReadOnlyDictionary<string, IReadOnlyList<Guid>> Excluded);

/// <summary>An assunto of the catalog; CompanyId is set when it belongs to one company (its internal videos).</summary>
public sealed record PlanSubjectCourse(Guid Id, string Title, string? Description, int VideoCount, Guid? CategoryId = null, Guid? CompanyId = null);

public sealed record SetSubjectCompanyRequest(Guid? CompanyId);

public sealed record SetPlanSubjectsRequest(IReadOnlyList<Guid>? ExcludedCourseIds);

public sealed record SipatCatalogResponse(
    IReadOnlyList<PlatformCourseResponse> Courses,
    IReadOnlyList<PlatformLibraryVideoResponse> Videos,
    IReadOnlyList<GameModuleResponse> Games,
    IReadOnlyList<CourseCategoryResponse>? Categories = null,
    IReadOnlyList<VideoSubjectResponse>? Subjects = null,
    IReadOnlyList<VideoSubjectsResponse>? VideoSubjects = null);

public sealed record PlatformCourseResponse(
    Guid Id,
    string Title,
    string? Description,
    DateTimeOffset CreatedAt,
    string Status,
    bool GamificationEnabled,
    IReadOnlyList<PlatformCourseVideoResponse> Videos,
    string GameType,
    IReadOnlyList<CourseModulePlacementDto> Modules,
    string? CoverUrl,
    IReadOnlyList<PlatformCourseLessonDto>? Lessons = null,
    Guid? CategoryId = null,
    Guid? TenantId = null,
    bool IsReadySipat = false,
    bool OpensByDay = false);

public sealed record PlatformCourseLessonDto(Guid Id, string Title, string? Description, IReadOnlyList<Guid> VideoIds);

public sealed record SetPlatformCourseStructureRequest(IReadOnlyList<CourseLessonRequest>? Lessons);

public sealed record CourseLessonRequest(Guid? Id, string? Title, string? Description, IReadOnlyList<CourseLessonVideoRequest>? Videos);

public sealed record CourseLessonVideoRequest(Guid VideoId, string? Title);

public sealed record CourseModulePlacementDto(Guid ModuleId, int AfterVideoCount);

public sealed record GameQuestionDto(string? Text, IReadOnlyList<string>? Options, int CorrectIndex);

public sealed record SaveGameModuleRequest(
    string? Title,
    string? GameType,
    IReadOnlyList<GameQuestionDto>? Questions,
    GameContent? Content = null,
    bool? CountsForRanking = null,
    string? Difficulty = null)
{
    /// <summary>The level asked for; null when it was not said, or is not one there is.</summary>
    internal GameDifficulty? Level => Enum.TryParse<GameDifficulty>(Difficulty, true, out var level) && Enum.IsDefined(level) ? level : null;
}

public sealed record SetGamesRankingRequest(IReadOnlyList<Guid>? Ids, bool Counts);

public sealed record GameModuleResponse(
    Guid Id,
    string Title,
    string GameType,
    IReadOnlyList<GameQuestionDto> Questions,
    DateTimeOffset CreatedAt,
    int UsageCount,
    GameContent? Content = null,
    Guid? TenantId = null,
    string? CompanyName = null,
    bool CountsForRanking = false,
    string Difficulty = nameof(GameDifficulty.Medium),
    // of the company's games: whether whoever asks may change it
    bool CanChange = true);

public sealed record SaveProgramRequest(string? Title, IReadOnlyList<ProgramDayDto>? Days);

public sealed record ProgramResponse(Guid Id, string Title, IReadOnlyList<ProgramDayDto> Days, DateTimeOffset CreatedAt);

public sealed record SetCourseModulesRequest(IReadOnlyList<CourseModulePlacementDto>? Items);

public sealed record SetVideoCheckpointsRequest(IReadOnlyList<VideoCheckpointDto>? Items);
