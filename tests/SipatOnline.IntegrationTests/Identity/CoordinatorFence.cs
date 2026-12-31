using SipatOnline.IntegrationTests.Support;

namespace SipatOnline.IntegrationTests.Identity;

/// <summary>
/// The fence of the coordinator written down: the addresses of the administration, the ones they may come through and
/// what is tried at each against what is of another unit.
/// </summary>
public abstract class CoordinatorFence
{
    /// <summary>What a coordinator reads. A new address for them is a decision.</summary>
    protected static readonly string[] Reads =
    [
        "GET /api/admin/capabilities",
        "GET /api/admin/comments",
        "GET /api/admin/comments/attention",
        "GET /api/admin/comments/muted",
        "GET /api/admin/company-videos",
        "GET /api/admin/draws",
        "GET /api/admin/draws/preview",
        "GET /api/admin/draws/preview/urn",
        "GET /api/admin/draws/schedule",
        "GET /api/admin/draws/{drawId:guid}",
        "GET /api/admin/draws/{drawId:guid}/live",
        "GET /api/admin/draws/{drawId:guid}/prizes/{prize:int}/photo",
        "GET /api/admin/draws/{drawId:guid}/record",
        "GET /api/admin/draws/{drawId:guid}/urn",
        "GET /api/admin/help/requests",
        "GET /api/admin/help/requests/{id:long}",
        "GET /api/admin/learning/certificates",
        "GET /api/admin/learning/certificates/people",
        "GET /api/admin/learning/certificates/people/{participantId:guid}",
        "GET /api/admin/learning/certificates/zip",
        "GET /api/admin/learning/participants/{participantId:guid}/outcomes",
        "GET /api/admin/learning/participants/{participantId:guid}/report",
        "GET /api/admin/learning/participation",
        "GET /api/admin/registry",
        "GET /api/admin/registry/people",
        "GET /api/admin/signup",
        "GET /api/admin/signup/requests",
        "GET /api/admin/signup/requests/clean",
        "GET /api/admin/signup/waiting",
        "GET /api/admin/sipat-catalog",
        "GET /api/admin/sipat-catalog/courses/{courseId:guid}/cover",
        "GET /api/admin/sipat-plans",
        "GET /api/admin/sipats",
        "GET /api/admin/sipats/{sipatEventId:guid}",
        "GET /api/admin/sipats/{sipatId:guid}/audience",
        "GET /api/admin/sipats/{sipatId:guid}/plan",
        "GET /api/admin/training-editor/courses/{courseId:guid}",
        "GET /api/admin/training-editor/courses/{courseId:guid}/cover",
        "GET /api/admin/training-editor/modules",
        "GET /api/admin/training-editor/sipats/{sipatId:guid}",
        "GET /api/admin/training-editor/videos/{videoId:guid}/file",
        "GET /api/admin/training-editor/videos/{videoId:guid}/thumbnail",
        "GET /api/admin/users/participants",
        "GET /api/admin/users/participants/profiles",
    ];

    /// <summary>
    /// What a coordinator tries with everything that is not theirs. <c>Refused</c>: it may not be accepted at all; the
    /// others take lists, answer what they left out, and change nothing. Without a scenario, only the addresses.
    /// </summary>
    private protected static IEnumerable<(string Address, string Path, object? Body, bool Refused)> Tries(CoordinatorScenario? scenario)
    {
        var tries = new List<(string Address, string Path, object? Body, bool Refused)>();
        Guid of(Func<CoordinatorScenario, Guid> id) => scenario is null ? Guid.Empty : id(scenario);
        long number(Func<CoordinatorScenario, long> id) => scenario is null ? 0 : id(scenario);
        var (vilaVelha, serra, sector) = (of(s => s.VilaVelha), of(s => s.Serra), of(s => s.SerraSector));
        // of another unit, of none, above them, and themselves: an account that is not theirs to change
        Guid[] people = [of(s => s.Sergio), of(s => s.Selma), of(s => s.Unplaced), of(s => s.CidaId)];
        void Try(string address, string path, object? body, bool refused = true) => tries.Add((address, path, body, refused));

        // people
        foreach (var person in people)
        {
            Try("PUT /api/admin/users/{userId:guid}/profile", $"/api/admin/users/{person}/profile", new { registrationNumber = "777", unitId = vilaVelha });
            Try("PUT /api/admin/users/{userId:guid}/display-name", $"/api/admin/users/{person}/display-name", new { displayName = "Nome Trocado" });
            Try("PUT /api/admin/users/{userId:guid}/status", $"/api/admin/users/{person}/status", new { isActive = false });
            Try("PUT /api/admin/users/{userId:guid}/login", $"/api/admin/users/{person}/login", new { loginIdentifier = "outro-login" });
            Try("PUT /api/admin/users/{userId:guid}/password", $"/api/admin/users/{person}/password", new { newPassword = "OutraSenha123" });
        }

        // their own people, to where they do not reach: another unit, or none
        foreach (var unit in new Guid?[] { serra, null })
        {
            Try("PUT /api/admin/users/{userId:guid}/profile", $"/api/admin/users/{of(s => s.Vera)}/profile", new { unitId = unit });
            Try("PUT /api/admin/users/placement", "/api/admin/users/placement", new { userIds = new[] { of(s => s.Vera) }, field = "unit", valueId = unit });
        }

        Try("PUT /api/admin/users/placement", "/api/admin/users/placement", new { userIds = people, field = "unit", valueId = vilaVelha }, refused: false);
        Try("POST /api/admin/users/delete", "/api/admin/users/delete", new { userIds = people }, refused: false);
        Try("POST /api/admin/users/import", "/api/admin/users/import", new
        {
            dryRun = false,
            rows = new object[]
            {
                new { row = 2, name = "Nome Trocado", login = $"{CoordinatorScenario.Hidden}.sergio", unit = "Vila Velha" },
                new { row = 3, name = "Nome Trocado", login = $"{CoordinatorScenario.Hidden}.solto" },
                new { row = 4, name = "Fulano de Tal", login = "fulano", unit = $"{CoordinatorScenario.Hidden} unidade", password = "SenhaInicial123" },
                new { row = 5, name = "Beltrano de Tal", login = "beltrano", unit = "Unidade Inventada", password = "SenhaInicial123" },
                new { row = 6, name = "Nome Trocado", login = "cida" },
            }
        }, refused: false);
        Try("POST /api/admin/users/import", "/api/admin/users/import", new
        {
            dryRun = false,
            defaultUnitId = serra,
            rows = new object[] { new { row = 2, name = "Fulano de Tal", login = "fulano", password = "SenhaInicial123" } }
        });
        Try("DELETE /api/admin/profile/pictures/{userId:guid}", $"/api/admin/profile/pictures/{of(s => s.Sergio)}", null);

        // units and sectors
        Try("POST /api/admin/registry/units/{id:guid}/sectors", $"/api/admin/registry/units/{serra}/sectors", new { names = new[] { "Novo" } });
        Try("DELETE /api/admin/registry/units/{id:guid}/sectors/{sectorId:guid}", $"/api/admin/registry/units/{serra}/sectors/{sector}", null);
        Try("POST /api/admin/registry/audience-count", "/api/admin/registry/audience-count", new { targets = new[] { new { unitId = serra } } }, refused: false);
        Try("POST /api/admin/registry/audience-people", "/api/admin/registry/audience-people", new { targets = new[] { new { unitId = serra } } }, refused: false);

        // a training for who is not theirs, said or copied
        var start = new DateTimeOffset(DateTime.UtcNow.Date, TimeSpan.Zero);
        object[] audiences =
        [
            Training(new { targets = Array.Empty<object>() }), Training(new { targets = new[] { new { unitId = serra } } }), Training(new { }),
            Training(new { targets = new object[] { new { unitId = vilaVelha }, new { unitId = serra } } }), Training(new { targets = new[] { new { sectorId = sector } } }),
            Training(new { audienceFrom = of(s => s.Theirs) }), Training(new { audienceFrom = of(s => s.Everyones) }), Training(new { audienceFrom = of(s => s.Draft) }),
            Training(new { audienceFrom = of(s => s.Both) })
        ];
        foreach (var audience in audiences) Try("POST /api/admin/sipats", "/api/admin/sipats", audience);
        foreach (var targets in new object[] { Array.Empty<object>(), new[] { new { unitId = serra } }, new object[] { new { unitId = vilaVelha }, new { unitId = serra } }, new[] { new { sectorId = sector } } })
            Try("PUT /api/admin/sipats/{sipatId:guid}/audience", $"/api/admin/sipats/{of(s => s.Own)}/audience", new { targets });

        // the trainings of another unit and the drafts of the company, which do not exist to them; and the ones they only see
        foreach (var training in new[] { of(s => s.Theirs), of(s => s.Draft), of(s => s.Everyones), of(s => s.Both) })
        {
            Try("PUT /api/admin/sipats/{sipatEventId:guid}", $"/api/admin/sipats/{training}", Training(new { title = "Nome trocado" }));
            Try("POST /api/admin/sipats/{sipatEventId:guid}/cancel", $"/api/admin/sipats/{training}/cancel", null);
            Try("POST /api/admin/sipats/{sipatEventId:guid}/reactivate", $"/api/admin/sipats/{training}/reactivate", null);
            Try("PUT /api/admin/sipats/{sipatId:guid}/audience", $"/api/admin/sipats/{training}/audience", new { targets = new[] { new { unitId = vilaVelha } } });
            Try("PUT /api/admin/sipats/{sipatId:guid}/plan", $"/api/admin/sipats/{training}/plan", new { days = new[] { new { title = "Dia", date = start.ToString("yyyy-MM-dd"), videoIds = Array.Empty<Guid>(), gameIds = Array.Empty<Guid>() } } });
            Try("DELETE /api/admin/sipats/{sipatId:guid}", $"/api/admin/sipats/{training}", null);
            Try("POST /api/admin/sipats/{sipatId:guid}/plan/launch", $"/api/admin/sipats/{training}/plan/launch", null);
            Try("POST /api/admin/sipats/{sipatId:guid}/plan/copy-from/{sourceId:guid}", $"/api/admin/sipats/{training}/plan/copy-from/{of(s => s.Own)}", null);
            Try("POST /api/admin/sipats/{sipatId:guid}/week", $"/api/admin/sipats/{training}/week", null);
            var course = scenario is null ? Guid.Empty : scenario.CourseOf(training);
            const string editor = "/api/admin/training-editor/courses/{courseId:guid}";
            var at = $"/api/admin/training-editor/courses/{course}";
            Try($"PUT {editor}", at, new { title = "Nome trocado" });
            Try($"PUT {editor}/structure", $"{at}/structure", new { lessons = Array.Empty<object>() });
            Try($"PUT {editor}/cover", $"{at}/cover", null);
            Try($"DELETE {editor}/cover", $"{at}/cover", null);
            Try($"PUT {editor}/modules", $"{at}/modules", new { items = new[] { new { moduleId = of(s => s.Game), afterVideoCount = 0 } } });
            Try($"PUT {editor}/videos/{{videoId:guid}}/checkpoints", $"{at}/videos/{Guid.NewGuid()}/checkpoints", new { items = Array.Empty<object>() });
        }

        foreach (var source in new[] { of(s => s.Theirs), of(s => s.Draft) })
            Try("POST /api/admin/sipats/{sipatId:guid}/plan/copy-from/{sourceId:guid}", $"/api/admin/sipats/{of(s => s.Own)}/plan/copy-from/{source}", null);
        Try("PUT /api/admin/training-editor/modules/{moduleId:guid}", $"/api/admin/training-editor/modules/{of(s => s.Game)}", CoordinatorScenario.Quiz("Jogo trocado"));
        Try("DELETE /api/admin/training-editor/modules/{moduleId:guid}", $"/api/admin/training-editor/modules/{of(s => s.Game)}", null);

        // comments and help
        var comment = number(s => s.Comment);
        Try("POST /api/admin/comments/{commentId:long}/replies", $"/api/admin/comments/{comment}/replies", new { text = "Oi" });
        Try("POST /api/admin/comments/{commentId:long}/remove", $"/api/admin/comments/{comment}/remove", null);
        Try("POST /api/admin/comments/{commentId:long}/keep", $"/api/admin/comments/{comment}/keep", null);
        Try("POST /api/admin/comments/{commentId:long}/release", $"/api/admin/comments/{comment}/release", null);
        foreach (var person in people) Try("PUT /api/admin/comments/muted/{userId:guid}", $"/api/admin/comments/muted/{person}", new { muted = true });
        Try("POST /api/admin/help/requests/{id:long}/messages", $"/api/admin/help/requests/{number(s => s.Help)}/messages", new { text = "Oi" });
        Try("POST /api/admin/help/requests/{id:long}/close", $"/api/admin/help/requests/{number(s => s.Help)}/close", null);

        // who comes in
        foreach (var link in new[]
        {
            CoordinatorScenario.SignupLink("Outra unidade", serra), CoordinatorScenario.SignupLink("Empresa inteira", null),
            CoordinatorScenario.SignupLink("Na hora", vilaVelha, instant: true), CoordinatorScenario.SignupLink("Lista do RH", vilaVelha, rosterOnly: true)
        })
            Try("POST /api/admin/signup/links", "/api/admin/signup/links", link);
        var theirLink = $"/api/admin/signup/links/{of(s => s.Link)}";
        Try("PUT /api/admin/signup/links/{id:guid}", theirLink, CoordinatorScenario.SignupLink("Meu agora", vilaVelha));
        Try("POST /api/admin/signup/links/{id:guid}/key", $"{theirLink}/key", null);
        Try("POST /api/admin/signup/links/{id:guid}/trust", $"{theirLink}/trust", null);
        Try("DELETE /api/admin/signup/links/{id:guid}", theirLink, null);
        Guid[] waiting = [of(s => s.Request), of(s => s.RequestWithoutUnit)];
        foreach (var decision in new[] { "approve", "refuse", "not-mine" })
            Try($"POST /api/admin/signup/requests/{decision}", $"/api/admin/signup/requests/{decision}", new { ids = waiting }, refused: false);
        foreach (var request in waiting) Try("PUT /api/admin/signup/requests/{id:guid}", $"/api/admin/signup/requests/{request}", new { name = "Nome Trocado", registration = "777", unitId = vilaVelha });
        foreach (var unit in new Guid?[] { serra, null })
            Try("PUT /api/admin/signup/requests/{id:guid}", $"/api/admin/signup/requests/{of(s => s.Paulo)}", new { name = "Paulo Vila", registration = "9003", unitId = unit });
        return tries;

        object Training(object with)
        {
            var training = new Dictionary<string, object?> { ["title"] = "SIPAT nova", ["description"] = null, ["startsAt"] = start, ["endsAt"] = start.AddDays(5) };
            foreach (var property in with.GetType().GetProperties()) training[property.Name] = property.GetValue(with);
            return training;
        }
    }

    private protected static string Fill(string pattern, CoordinatorScenario scenario, Guid? training = null)
    {
        var of = training ?? scenario.Theirs;
        var id = pattern.Contains("/links/", StringComparison.Ordinal) ? scenario.Link
            : pattern.Contains("/requests/", StringComparison.Ordinal) ? scenario.Request
            : pattern.Contains("/roster/", StringComparison.Ordinal) ? scenario.RosterLine
            : pattern.Contains("/sectors/{id", StringComparison.Ordinal) ? scenario.SerraSector : scenario.Serra;
        return pattern
            .Replace("{sipatId:guid}", $"{of}").Replace("{sipatEventId:guid}", $"{of}").Replace("{sourceId:guid}", $"{of}")
            .Replace("{courseId:guid}", pattern.Contains("{courseId", StringComparison.Ordinal) ? $"{scenario.CourseOf(of)}" : string.Empty)
            .Replace("{userId:guid}", $"{scenario.Sergio}").Replace("{participantId:guid}", $"{scenario.Sergio}")
            .Replace("{moduleId:guid}", $"{scenario.Game}").Replace("{gameId:guid}", $"{scenario.Game}")
            .Replace("{commentId:long}", $"{scenario.Comment}").Replace("{id:long}", $"{scenario.Help}")
            .Replace("{id:guid}", $"{id}").Replace("{sectorId:guid}", $"{scenario.SerraSector}").Replace("{reportId:guid}", $"{scenario.ChatReport}")
            .Replace("{messageId:long}", $"{scenario.GeneralMessage}").Replace("{slot}", "cover")
            .Replace("{videoId:guid}", $"{Guid.NewGuid()}").Replace("{trackId:guid}", $"{Guid.NewGuid()}").Replace("{lessonId:guid}", $"{Guid.NewGuid()}")
            .Replace("{templateId:guid}", $"{Guid.NewGuid()}");
    }
}
