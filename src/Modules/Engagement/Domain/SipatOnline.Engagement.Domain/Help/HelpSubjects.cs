namespace SipatOnline.Engagement.Domain.Help;

/// <summary>What a request or a frequent question is about. Who asks picks one, each side from its own list.</summary>
public static class HelpSubjects
{
    public const string Other = "outro";

    private static readonly string[] OfPeople = ["video", "jogo", "treinamento", "certificado", "cadastro"];
    private static readonly string[] OfAdministration = ["pessoas", "conteudo", "jogo", "certificado", "relatorio", "aparencia", "plano"];

    /// <summary>The subject as it is kept: one nobody knows, or of the other side, is "another subject".</summary>
    public static string Of(string? value, bool toOperation) => Pick(value, toOperation ? OfAdministration : OfPeople);

    public static string OfAny(string? value) => Pick(value, [.. OfPeople, .. OfAdministration]);

    public static string NameOf(string subject) => subject switch
    {
        "video" => "Vídeo",
        "jogo" => "Jogos",
        "treinamento" => "Treinamento",
        "certificado" => "Certificado",
        "cadastro" => "Meu cadastro",
        "pessoas" => "Participantes e acessos",
        "conteudo" => "Conteúdos e vídeos",
        "relatorio" => "Acompanhamento e relatórios",
        "aparencia" => "Identidade visual",
        "plano" => "Plano e contrato",
        _ => "Outro assunto"
    };

    private static string Pick(string? value, string[] known) => value is not null && known.Contains(value) ? value : Other;
}
