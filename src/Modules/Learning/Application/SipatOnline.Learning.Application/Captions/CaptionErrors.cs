using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Learning.Application.Captions;

/// <summary>The refusals of the subtitles of a video and of their queue.</summary>
public static class CaptionErrors
{
    /// <summary>It is not in the library, plays from a link, or is not ready yet.</summary>
    public static DomainError VideoNotReady { get; } =
        new("captions.video_not_ready", "Só dá para legendar um vídeo da biblioteca que já está pronto.", ErrorKind.NotFound);

    public static DomainError NotMade { get; } =
        new("captions.not_made", "Este vídeo ainda não tem esta legenda.", ErrorKind.NotFound);

    public static DomainError LanguageUnknown { get; } =
        new("captions.language_unknown", "Não há legendas neste idioma.", ErrorKind.NotFound);

    public static DomainError NothingToTranslate { get; } =
        new("captions.nothing_to_translate", "Este vídeo ainda não tem legenda em português para traduzir.");

    public static DomainError FileInvalid { get; } =
        new("captions.file_invalid", "Envie um arquivo de legenda .vtt com pelo menos uma fala.");

    /// <summary>The item is not in the queue of the subtitles, of their translations or of the dubs.</summary>
    public static DomainError NotWaiting { get; } =
        new("queue.not_waiting", "Este item não está esperando na fila.");
}
