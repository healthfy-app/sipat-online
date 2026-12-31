namespace SipatOnline.Api.Docs;

/// <summary>The menu of the page: whose address each route is, and what it is about, in the words of the screens.</summary>
internal static class ApiAreaNames
{
    private const string Collaborator = "Colaborador";
    private const string Entrance = "Entrada e cadastro";
    private const string System = "Sistema";

    /// <summary>In the order of the menu. What is under none of these is of whoever does the trainings.</summary>
    private static readonly IReadOnlyList<(string Under, string Area)> Addresses =
    [
        ("/api/platform", "Operação"),
        ("/api/admin", "Empresa"),
        ("/api/tenant", "Empresa"),
        ("/api/partner", "Parceiro"),
        ("/api/learning", Collaborator),
        ("/api/identity", Entrance),
        ("/api/signup", Entrance),
        ("/api/training-links", Entrance),
        ("/api/site", "Site de vendas"),
        ("/api/client-errors", System),
        ("/api/client-vitals", System),
        ("/health", System)
    ];

    private static readonly IReadOnlyDictionary<string, string> Subjects = new Dictionary<string, string>
    {
        ["Certificates"] = "Certificados",
        ["Chat"] = "Chat",
        ["Comments"] = "Comentários",
        ["Comments moderation"] = "Moderação dos comentários",
        ["Company provisioning"] = "Empresas",
        ["Company registry"] = "Unidades e setores",
        ["Company renewal"] = "Renovação",
        ["Company videos"] = "Vídeos da empresa",
        ["Course categories"] = "Categorias",
        ["Game extras"] = "Jogos extras",
        ["Game ranking"] = "Ranking dos jogos",
        ["Health"] = "Saúde do servidor",
        ["Help"] = "Ajuda",
        ["Help desk"] = "Ajuda às pessoas",
        ["Help of the platform"] = "Suporte às empresas",
        ["Identity"] = "Sessão e senha",
        ["Learning"] = "Treinamentos",
        ["Learning activities"] = "Atividades do dia",
        ["Learning reports"] = "Participação",
        ["Observability"] = "Erros e desempenho",
        ["Observation"] = "Modo observador",
        ["Partner panel"] = "Painel",
        ["Partners"] = "Parceiros",
        ["Plan subjects"] = "Assuntos de cada plano",
        ["Platform course catalog"] = "Treinamentos, vídeos e jogos",
        ["Platform identity"] = "Superusuários",
        ["Platform operations"] = "Plataforma",
        ["Playback quality"] = "Desempenho dos vídeos",
        ["Privacy"] = "Privacidade",
        ["Prize draws"] = "Sorteios",
        ["Profile"] = "Perfil",
        ["Signup"] = "Autocadastro",
        ["Signup administration"] = "Cadastros para liberar",
        ["SIPAT catalog"] = "Catálogo da montagem",
        ["SIPAT events"] = "Treinamentos da empresa",
        ["SIPAT plan"] = "Montagem dos dias",
        ["Site"] = "Pedidos e orçamentos",
        ["Tenant"] = "Aparência",
        ["Training audience"] = "Quem recebe o treinamento",
        ["Training editor"] = "Edição do treinamento",
        ["User management"] = "Pessoas",
        ["Video details"] = "Detalhes do vídeo",
        ["Video likes"] = "Curtidas"
    };

    public static IEnumerable<string> InOrder => Addresses.Select(address => address.Area).Distinct();

    public static string Of(PathString path) =>
        Addresses.FirstOrDefault(address => path.StartsWithSegments(address.Under)).Area ?? Collaborator;

    /// <summary>What the routes of a tag are about; one that nobody named yet is shown as it is in the code.</summary>
    public static string Subject(string? tag) => tag is null ? System : Subjects.GetValueOrDefault(tag, tag);
}
