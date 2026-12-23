using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Learning.Domain.Quality;

/// <summary>The one refusal of what the browser says of a playback: which field is wrong is not told.</summary>
public static class PlaybackQualityReportErrors
{
    public static DomainError Invalid { get; } = new("learning.playback_quality_invalid", "O resumo de qualidade do vídeo é inválido.");
}
