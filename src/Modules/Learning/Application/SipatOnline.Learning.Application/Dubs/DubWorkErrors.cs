namespace SipatOnline.Learning.Application.Dubs;

/// <summary>What the panel says of a dub that could not be made.</summary>
public static class DubWorkErrors
{
    /// <summary>For a failure nobody wrote a reason for.</summary>
    public const string NotDubbed = "Não foi possível fazer a dublagem agora. Tente de novo mais tarde.";

    public const string NoSubtitles = "O vídeo não tem legenda neste idioma para dublar.";

    public const string NoVoice = "Não há voz para este idioma.";

    public const string SubtitlesEmpty = "A legenda deste idioma está vazia.";
}
