namespace SipatOnline.Learning.Application.Captions;

/// <summary>What is said of subtitles: the name of each language, and what the history keeps of a request for many.</summary>
public static class CaptionWords
{
    /// <summary>The name each subtitle language shows in the player's menu.</summary>
    public static string NameOf(string language) => language switch
    {
        CaptionLanguages.Portuguese or "pt" => "Português",
        "es" => "Español",
        "en" => "English",
        CaptionLanguages.SignLanguage => "Libras",
        _ => language,
    };

    /// <summary>The videos that went to the queue at once: "es · 12 vídeos".</summary>
    public static string Asked(string language, int videos) => $"{language} · {videos} {(videos == 1 ? "vídeo" : "vídeos")}";
}
