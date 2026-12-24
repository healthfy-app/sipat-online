namespace SipatOnline.Learning.Application.Captions.Work;

/// <summary>What the panel says of subtitles, or of their translation, that could not be made.</summary>
public static class CaptionWorkErrors
{
    /// <summary>The two for a failure nobody wrote a reason for.</summary>
    public const string NotCaptioned = "Não foi possível fazer a legenda deste vídeo agora. Tente de novo mais tarde.";

    public const string NotTranslated = "Não foi possível traduzir a legenda agora. Tente de novo mais tarde.";

    public const string NothingToTranslate = "O vídeo não tem legenda em português para traduzir.";

    public const string PortugueseEmpty = "A legenda em português está vazia.";
}
