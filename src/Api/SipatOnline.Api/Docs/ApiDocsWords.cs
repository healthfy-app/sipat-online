using System.Globalization;
using SipatOnline.Api.Middleware;
using SipatOnline.BuildingBlocks.Application.Plans;

namespace SipatOnline.Api.Docs;

/// <summary>What the page of the API says, besides what the code says of itself.</summary>
internal static class ApiDocsWords
{
    public const string Title = "API da SIPAT Online";

    public const string Language = "pt";

    public const string Introduction =
        $"""
        Tudo aqui é lido do código a cada versão: as rotas, o que cada uma recebe, quem pode chamar e para que serve. A explicação de cada rota é o comentário que está no código, em inglês.

        - **Sessão:** vai no cookie de quem entrou, e vale só no endereço em que a pessoa entrou.
        - **Escrita:** toda mudança leva o token de `GET /api/identity/antiforgery` no cabeçalho `{Hosting.AntiforgeryServices.HeaderName}`. Quando esta página envia pedidos, ela mesma o coloca.
        - **Dentro de uma empresa:** a operação diz em qual empresa está no cabeçalho `{PlatformCompanyContextMiddleware.HeaderName}`.
        - **Empresa encerrada:** quando a rota não diz nada, a administração só lê e o colaborador não entra.
        """;

    public const string Success = "Deu certo. O que a rota devolve ainda não está descrito aqui.";

    public const string Refusal = "Recusa: `code` diz qual foi, e `detail` é a frase que a tela mostra";

    public const string Company = "A empresa em que a operação está";

    /// <summary>From the narrowest door to the widest: a route that asks for two is as narrow as the narrowest.</summary>
    private static readonly IReadOnlyList<(string Permission, string Who)> Doors =
    [
        ("ManagePlatform", "Operação"),
        ("ManagePartner", "Parceiro"),
        ("SeePartner", "Parceiro e operação"),
        ("ParticipateInLearning", "Colaborador"),
        ("ReadCompanyChat", "Operação e parceiro da empresa"),
        ("ManageCompany", "Administração da empresa"),
        ("ManageUnits", "Administração e coordenação")
    ];

    public static string Who(IReadOnlyCollection<string>? permissions) =>
        permissions is null ? "Sem sessão" : Doors.FirstOrDefault(door => permissions.Contains(door.Permission)).Who ?? "Quem tem sessão";

    public static string From(CompanyPlan plan) => $"A partir do {plan}";

    /// <summary>What the comment of the use case says, and then the rules of the door, one per line.</summary>
    public static string Route(string? purpose, RouteFacts route) => string.Join("\n", Lines(purpose, route));

    private static IEnumerable<string> Lines(string? purpose, RouteFacts route)
    {
        if (purpose is not null) yield return purpose + "\n";
        yield return $"- **Quem chama:** {Who(route.Permissions)}";
        if (route.Plan is { } plan) yield return $"- **Plano:** {From(plan)}";
        if (route.WhenClosed is { } who) yield return $"- **Empresa encerrada:** {Closed(who)}";
        if (route.BodyLimit is { } bytes) yield return $"- **Tamanho:** até {Size(bytes)}";
        if (route.IsLimited) yield return "- **Pedidos:** há um limite por minuto para cada endereço de rede; acima dele, 429";
        if (route.UseCase is { } useCase) yield return $"- **Caso de uso:** `{useCase.Name}`";
    }

    private static string Closed(StillAnswers who) => who switch
    {
        StillAnswers.Everyone => "continua para todos",
        StillAnswers.Collaborators => "continua só para o colaborador",
        StillAnswers.Administrators => "continua para a administração",
        _ => "fecha junto com a empresa"
    };

    private static string Size(long bytes) => bytes >= 1024 * 1024
        ? string.Create(CultureInfo.InvariantCulture, $"{bytes / (1024 * 1024)} MB")
        : string.Create(CultureInfo.InvariantCulture, $"{bytes / 1024} KB");
}
