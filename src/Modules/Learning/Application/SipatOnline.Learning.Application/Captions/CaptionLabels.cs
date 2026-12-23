namespace SipatOnline.Learning.Application.Captions;

/// <summary>The name each subtitle language shows in the player's menu.</summary>
public static class CaptionLabels
{
    public static string Of(string language) => language switch
    {
        CaptionLanguages.Portuguese or "pt" => "Português",
        "es" => "Español",
        "en" => "English",
        CaptionLanguages.SignLanguage => "Libras",
        _ => language,
    };
}
