using System.Net;
using Microsoft.EntityFrameworkCore;
using SipatOnline.Learning.Domain.Games;
using static SipatOnline.IntegrationTests.CatalogCalls;

namespace SipatOnline.IntegrationTests;

/// <summary>
/// The library as the operation keeps it (assuntos, companies of a video, categories, ready programs, games for the
/// ranking, what each plan uses).
/// </summary>
public sealed class CatalogLibraryApiTests
{
    private const string SubjectNotFound = "Um dos assuntos não foi encontrado.";

    [DockerFact]
    public async Task Assuntos_and_companies_are_put_on_the_videos_and_games()
    {
        await using var scenario = await TrainingAudienceScenario.StartAsync();
        await using var other = await scenario.OtherCompanyAsync("outra", "Outra");
        using var operation = await scenario.OperationAsync();
        var (first, second) = (await AddVideoAsync(scenario), await AddVideoAsync(scenario));
        var game = Id(await Send(operation, HttpMethod.Post, "modules", CoordinatorScenario.Quiz("Jogo da operação"), HttpStatusCode.Created));

        // the list: a name already there gives back that one, whatever its case and spaces
        var scaffold = await Send(operation, HttpMethod.Post, "subjects", new { name = "  Zelo   com andaimes " }, HttpStatusCode.Created);
        Assert.Equal("Zelo com andaimes", scaffold.GetProperty("name").GetString());
        Assert.Equal(Id(scaffold), Id(await Send(operation, HttpMethod.Post, "subjects", new { name = "ZELO COM ANDAIMES" })));
        var (a, b) = (Id(scaffold), Id(await Send(operation, HttpMethod.Post, "subjects", new { name = "Escadas de teste" }, HttpStatusCode.Created)));
        AssertRefused(await Send(operation, HttpMethod.Post, "subjects", new { name = "  " }, HttpStatusCode.BadRequest), "catalog.subject_name_required", "Escreva o nome do assunto.");
        AssertRefused(await Send(operation, HttpMethod.Post, "subjects", new { name = new string('a', 201) }, HttpStatusCode.BadRequest),
            "catalog.subject_name_too_long", "O nome do assunto pode ter até 200 letras.");
        var listed = (await Get(operation, $"{Catalog}/subjects")).EnumerateArray().Select(Id).ToList();
        Assert.True(listed.IndexOf(b) >= 0 && listed.IndexOf(b) < listed.IndexOf(a), "The assuntos are listed by name.");

        // of one video: exactly the ones given
        await Send(operation, HttpMethod.Put, $"videos/{Guid.NewGuid()}/subjects", new { subjectIds = new[] { a } }, HttpStatusCode.NotFound);
        AssertRefused(await Send(operation, HttpMethod.Put, $"videos/{first}/subjects", new { subjectIds = new[] { a, Guid.NewGuid() } }, HttpStatusCode.BadRequest),
            "catalog.subject_not_found", SubjectNotFound);
        Assert.Equal([a, b], TrainingAudienceScenario.Ids(await Send(operation, HttpMethod.Put, $"videos/{first}/subjects", new { subjectIds = new[] { a, b, a } }), "subjectIds"));
        await Send(operation, HttpMethod.Put, $"videos/{first}/subjects", new { subjectIds = new[] { b } });
        Assert.Equal([(first, b)], await Pairs(operation, "video-subjects", "videoId", "subjectIds"));

        // of many: the checked ones come in, the unchecked ones leave; a video that is gone is passed over
        await Send(operation, HttpMethod.Put, "videos/subjects", new { videoIds = new[] { first, second, Guid.NewGuid() }, add = new[] { a }, remove = new[] { b } }, HttpStatusCode.NoContent);
        AssertRefused(await Send(operation, HttpMethod.Put, "videos/subjects", new { videoIds = new[] { first }, add = new[] { Guid.NewGuid() } }, HttpStatusCode.BadRequest),
            "catalog.subject_not_found", SubjectNotFound);
        Assert.Equal(Sorted((first, a), (second, a)), await Pairs(operation, "video-subjects", "videoId", "subjectIds"));
        var offered = await scenario.Get("/api/admin/sipat-catalog");
        Assert.Contains(a, offered.GetProperty("subjects").EnumerateArray().Select(Id));
        Assert.Equal(2, offered.GetProperty("videoSubjects").GetArrayLength());

        // of a game
        await Send(operation, HttpMethod.Put, $"modules/{Guid.NewGuid()}/subjects", new { subjectIds = new[] { a } }, HttpStatusCode.NotFound);
        AssertRefused(await Send(operation, HttpMethod.Put, $"modules/{game}/subjects", new { subjectIds = new[] { Guid.NewGuid() } }, HttpStatusCode.BadRequest),
            "catalog.subject_not_found", SubjectNotFound);
        Assert.Equal([a], TrainingAudienceScenario.Ids(await Send(operation, HttpMethod.Put, $"modules/{game}/subjects", new { subjectIds = new[] { a } }), "subjectIds"));
        Assert.Equal([(game, a)], await Pairs(operation, "game-subjects", "moduleId", "subjectIds"));

        // deleted, it leaves the videos and the games it was on, and they stay
        await Send(operation, HttpMethod.Delete, $"subjects/{a}", new { }, HttpStatusCode.NoContent);
        await Send(operation, HttpMethod.Delete, $"subjects/{a}", new { }, HttpStatusCode.NotFound);
        Assert.Empty(await Pairs(operation, "video-subjects", "videoId", "subjectIds"));
        Assert.Empty(await Pairs(operation, "game-subjects", "moduleId", "subjectIds"));
        Assert.Equal(Sorted(first, second), await VideosOf(scenario));

        // a video given to a company is only its; taken back, it is everyone's again
        AssertRefused(await Send(operation, HttpMethod.Put, "videos/companies", new { videoIds = new[] { first }, add = new[] { Guid.NewGuid() } }, HttpStatusCode.BadRequest),
            "catalog.company_not_found", "Uma das empresas não foi encontrada.");
        await Send(operation, HttpMethod.Put, "videos/companies", new { videoIds = new[] { first, Guid.NewGuid() }, add = new[] { other.TenantId } }, HttpStatusCode.NoContent);
        Assert.Equal([(first, other.TenantId)], await Pairs(operation, "video-companies", "videoId", "companyIds"));
        Assert.Equal([second], await VideosOf(scenario));
        Assert.Equal(Sorted(first, second), await VideosOf(other));
        await Send(operation, HttpMethod.Put, "videos/companies", new { videoIds = new[] { first }, remove = new[] { other.TenantId } }, HttpStatusCode.NoContent);
        Assert.Empty(await Pairs(operation, "video-companies", "videoId", "companyIds"));
        Assert.Equal(Sorted(first, second), await VideosOf(scenario));
    }

    [DockerFact]
    public async Task The_operation_keeps_categories_ready_trainings_plans_programs_and_the_ranking()
    {
        await using var scenario = await TrainingAudienceScenario.StartAsync();
        using var operation = await scenario.OperationAsync();
        var training = await CourseOfAsync(scenario, await scenario.TrainingAsync("Altura", 1));
        var model = Id(await Send(operation, HttpMethod.Post, "courses", new { title = "Modelo" }, HttpStatusCode.Created));

        // categories
        AssertRefused(await Send(operation, HttpMethod.Post, "categories", new { name = " " }, HttpStatusCode.BadRequest), "learning.category.invalid", "Informe o nome da categoria.");
        Assert.Equal(new string('c', 80), (await Send(operation, HttpMethod.Post, "categories", new { name = new string('c', 90) }, HttpStatusCode.Created)).GetProperty("name").GetString());
        var posture = Id(await Send(operation, HttpMethod.Post, "categories", new { name = "Postura" }, HttpStatusCode.Created));
        Assert.Equal(posture, Id(await Send(operation, HttpMethod.Post, "categories", new { name = " POSTURA " })));
        Assert.Equal(posture, Id((await Get(operation, $"{Catalog}/categories")).EnumerateArray().Last()));
        await Send(operation, HttpMethod.Put, $"categories/{Guid.NewGuid()}", new { name = "Outra" }, HttpStatusCode.NotFound);
        await Send(operation, HttpMethod.Delete, $"categories/{Guid.NewGuid()}", new { }, HttpStatusCode.NotFound);
        await Send(operation, HttpMethod.Put, $"courses/{Guid.NewGuid()}/category", new { categoryId = posture }, HttpStatusCode.NotFound);
        AssertRefused(await Send(operation, HttpMethod.Put, $"courses/{model}/category", new { categoryId = Guid.NewGuid() }, HttpStatusCode.BadRequest),
            "learning.category.invalid", "A categoria escolhida não existe.");

        // a model is offered ready, or deleted; a company's training is neither
        const string companys = "learning.platform_course.company_training";
        AssertRefused(await Send(operation, HttpMethod.Put, $"courses/{training}/ready-sipat", new { ready = true }, HttpStatusCode.Conflict),
            companys, "Só um modelo do Conteúdo pode ser oferecido como SIPAT pronta.");
        AssertRefused(await Send(operation, HttpMethod.Delete, $"courses/{training}", new { }, HttpStatusCode.Conflict),
            companys, "Este treinamento é de uma empresa. Cancele-o na tela de treinamentos da empresa.");
        await Send(operation, HttpMethod.Put, $"courses/{Guid.NewGuid()}/ready-sipat", new { ready = true }, HttpStatusCode.NotFound);
        AssertRefused(await Send(operation, HttpMethod.Put, $"courses/{model}", new { title = "Modelo", status = "Publicado", gameType = "Xadrez" }, HttpStatusCode.BadRequest),
            "learning.platform_course.status_invalid", "O status do curso é inválido.");
        AssertRefused(await Send(operation, HttpMethod.Put, $"courses/{model}", new { title = "Modelo", status = "draft", gameType = "Xadrez" }, HttpStatusCode.BadRequest),
            "learning.platform_course.game_type_invalid", "O tipo de jogo informado é inválido.");
        Assert.Equal("Selecione uma foto para o curso.", (await SendFile(operation, HttpMethod.Put, $"{Catalog}/courses/{model}/cover", "foto", [], HttpStatusCode.BadRequest)).GetProperty("title").GetString());

        // what each plan uses
        AssertRefused(await Send(operation, HttpMethod.Put, "plan-subjects/Platina", new { }, HttpStatusCode.BadRequest), "tenant.plan.invalid", "Escolha um plano válido: Bronze, Prata, Ouro ou Diamante.");
        AssertRefused(await Send(operation, HttpMethod.Put, $"plan-subjects/courses/{Guid.NewGuid()}/company", new { companyId = scenario.TenantId }, HttpStatusCode.NotFound),
            "tenant.subject.not_found", "O assunto não foi encontrado.");
        AssertRefused(await Send(operation, HttpMethod.Put, $"plan-subjects/courses/{model}/company", new { companyId = Guid.NewGuid() }, HttpStatusCode.NotFound),
            "tenant.plan.not_found", "A empresa não foi encontrada.");

        // many games at once count for the ranking, or stop
        var game = Id(await Send(operation, HttpMethod.Post, "modules", CoordinatorScenario.Quiz("Jogo da operação"), HttpStatusCode.Created));
        object Marked(params Guid[] ids) => new { ids, counts = true };
        Assert.Equal(1, (await Send(operation, HttpMethod.Put, "modules/ranking", Marked(game, game))).GetProperty("changed").GetInt32());
        Assert.Equal(0, (await Send(operation, HttpMethod.Put, "modules/ranking", Marked(game))).GetProperty("changed").GetInt32());
        Assert.True((await Get(operation, $"{Catalog}/modules")).EnumerateArray().Single(item => Id(item) == game).GetProperty("countsForRanking").GetBoolean());
        AssertRefused(await Send(operation, HttpMethod.Put, "modules/ranking", Marked(), HttpStatusCode.BadRequest), GameErrors.SelectionInvalid.Code, GameErrors.SelectionInvalid.Message);
        AssertRefused(await Send(operation, HttpMethod.Post, "modules", new { title = "Jogo", gameType = "Xadrez" }, HttpStatusCode.BadRequest),
            "learning.platform_course.game_type_invalid", "O tipo de jogo informado é inválido.");

        // the ready programs, each change with its line in the history
        var video = await AddVideoAsync(scenario);
        object Program(string title) => new { title, days = new[] { new { title = "Dia 1", videoIds = new[] { video }, gameIds = new[] { game } } } };
        Assert.Equal("learning.program.title_invalid", (await Send(operation, HttpMethod.Post, "programs", Program(" "), HttpStatusCode.BadRequest)).GetProperty("code").GetString());
        var program = Id(await Send(operation, HttpMethod.Post, "programs", Program("Semana da altura"), HttpStatusCode.Created));
        Assert.Equal("Semana revista", (await Send(operation, HttpMethod.Put, $"programs/{program}", Program(" Semana revista "))).GetProperty("title").GetString());
        await Send(operation, HttpMethod.Put, $"programs/{Guid.NewGuid()}", Program("Outra"), HttpStatusCode.NotFound);
        Assert.Equal([program], (await Get(operation, $"{Catalog}/programs")).EnumerateArray().Select(Id));
        await Send(operation, HttpMethod.Delete, $"programs/{program}", new { }, HttpStatusCode.NoContent);
        await Send(operation, HttpMethod.Delete, $"programs/{program}", new { }, HttpStatusCode.NotFound);
        Assert.Equal(["learning.program.created", "learning.program.deleted", "learning.program.updated"], await QueryAsync(scenario, db =>
            db.AuditEntries.AsNoTracking().Where(entry => entry.SubjectId == program.ToString("D")).Select(entry => entry.Action).OrderBy(action => action).ToArrayAsync()));
    }
}
