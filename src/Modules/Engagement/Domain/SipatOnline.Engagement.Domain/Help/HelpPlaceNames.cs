namespace SipatOnline.Engagement.Domain.Help;

/// <summary>How the place a request of help came from is named: a screen of ours, a training, or a day of one.</summary>
public static class HelpPlaceNames
{
    /// <summary>A day, by the training it is of and its own name.</summary>
    public static string? Day(string training, string day) => HelpWords.Line($"{training} › {day}");

    /// <summary>A training, under the page it was opened from: the participant's or the administration's.</summary>
    public static string? Training(string training, bool learning) => HelpWords.Line($"{(learning ? "Meus treinamentos" : "Conteúdos")} › {training}");

    /// <summary>A screen, by the parts of its address; null for one that says nothing.</summary>
    public static string? Screen(string[] address) => address switch
    {
        ["learning"] or ["learning", "treinamentos", ..] => "Meus treinamentos",
        ["learning", "certificates"] => "Meus certificados",
        ["learning", "ranking"] or ["admin", "ranking"] => "Ranking dos jogos",
        ["perfil"] => "Meu perfil",
        ["admin", "dashboard"] => "Visão geral",
        ["admin", "treinamentos"] => "Conteúdos",
        ["admin", "videos"] => "Vídeos da empresa",
        ["admin", "certificados"] => "Certificados",
        ["admin", "curtidas"] => "Curtidas",
        ["admin", "plano"] => "Plano",
        ["admin", "learning"] => "Colaboradores",
        ["admin", "administracao"] => "Administração",
        ["admin", "autocadastro"] => "Autocadastro",
        ["admin", "comentarios"] => "Comentários",
        ["admin", "cadastro"] => "Unidades e setores",
        ["admin", "appearance"] => "Identidade visual",
        _ => null
    };
}
