using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Learning.Application.Participation;

/// <summary>Why a video does not start playing for a participant.</summary>
public static class PlaybackErrors
{
    private const string UnavailableCode = "learning.video_asset_unavailable";

    public static DomainError IdentitiesRequired { get; } =
        new("learning.playback.identities_required", "Não foi possível iniciar esta reprodução.");

    public static DomainError VideoNotFound { get; } = new(UnavailableCode, "Vídeo não encontrado.");

    public static DomainError ReferenceInvalid { get; } = new(UnavailableCode, "Referência de vídeo inválida.");

    /// <summary>It is still converting, or its conversion failed.</summary>
    public static DomainError NotReady { get; } = new(UnavailableCode, "Este vídeo ainda está sendo preparado.");

    public static DomainError Unavailable { get; } = new(UnavailableCode, "Este vídeo não está disponível.");

    public static DomainError NotConfigured { get; } = new(UnavailableCode, "Este vídeo ainda não está configurado neste ambiente.");
}
