namespace SipatOnline.Engagement.Domain.Help;

/// <summary>How people read the subject of a request or of a frequent question.</summary>
public static class HelpSubjectNames
{
    public static string Of(string subject) => subject switch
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
}
