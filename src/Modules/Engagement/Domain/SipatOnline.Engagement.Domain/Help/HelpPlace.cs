namespace SipatOnline.Engagement.Domain.Help;

/// <summary>
/// Where the person was when they asked, out of the address of the page. The address comes from the browser, so only the
/// ones of our own screens say something. A day of a training, or a training, is said by its name, which has to be looked
/// up: <see cref="Day"/> and <see cref="Training"/> carry what to look for; <see cref="Name"/> is already the name.
/// </summary>
public sealed record HelpPlace(string? Name, Guid? Day, Guid? Training)
{
    public static HelpPlace Nowhere { get; } = new(null, null, null);

    public static HelpPlace Of(string? address)
    {
        if (address is not { Length: > 0 and <= 300 } || address[0] != '/') return Nowhere;
        var parts = address.Split('/', StringSplitOptions.RemoveEmptyEntries);
        if (parts is ["learning", "tracks", var track, ..] && Guid.TryParse(track, out var day)) return new HelpPlace(null, day, null);
        if (parts is ["admin", "treinamentos", var training, ..] && Guid.TryParse(training, out var id)) return new HelpPlace(null, null, id);
        return new HelpPlace(NameOf(parts), null, null);
    }

    /// <summary>A day, by the training it is of and its own name.</summary>
    public static string? DayName(string training, string day) => HelpWords.Line($"{training} › {day}");

    public static string? TrainingName(string training) => HelpWords.Line($"Conteúdos › {training}");

    private static string? NameOf(string[] parts) => parts switch
    {
        ["learning"] or ["learning", "treinamentos", ..] => "Meus treinamentos",
        ["learning", "certificates"] => "Meus certificados",
        ["learning", "ranking"] or ["admin", "ranking"] => "Ranking dos jogos",
        ["perfil"] => "Meu perfil",
        ["admin", "dashboard"] => "Visão geral",
        ["admin", "treinamentos"] => "Conteúdos",
        ["admin", "videos"] => "Vídeos da empresa",
        ["admin", "learning"] => "Colaboradores",
        ["admin", "administracao"] => "Administração",
        ["admin", "autocadastro"] => "Autocadastro",
        ["admin", "comentarios"] => "Comentários",
        ["admin", "cadastro"] => "Unidades e setores",
        ["admin", "appearance"] => "Identidade visual",
        _ => null
    };
}
