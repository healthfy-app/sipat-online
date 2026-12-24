using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Learning.Application.Dubs;

/// <summary>The refusals of the dub of a video.</summary>
public static class DubErrors
{
    /// <summary>The voice speaks the subtitles of the video in that language.</summary>
    public static DomainError NothingToSpeak { get; } =
        new("dubs.nothing_to_speak", "Este vídeo ainda não tem legenda neste idioma para dublar. Traduza a legenda primeiro.");

    public static DomainError PersonNotFound { get; } =
        new("dubs.person_not_found", "Esta pessoa não está na dublagem deste vídeo. Atualize a página e tente de novo.", ErrorKind.NotFound);
}
