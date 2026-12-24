using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Learning.Application.Distribution;

/// <summary>Why the days of a training cannot be delivered.</summary>
public static class DistributionErrors
{
    public static DomainError ActivitiesInvalid { get; } =
        new("learning.activity_invalid", "Revise os jogos e perguntas deste treinamento antes de publicar.");

    public static DomainError DayEmpty(string day) =>
        new("learning.program_day_empty",
            $"O dia \"{day}\" não tem vídeos. Abra o treinamento em Treinamentos, escolha um assunto para cada dia e salve.");

    public static DomainError DayVideoGone(string day) =>
        new("learning.program_video_invalid", $"Um vídeo do dia \"{day}\" não existe mais. Revise o treinamento.");
}
