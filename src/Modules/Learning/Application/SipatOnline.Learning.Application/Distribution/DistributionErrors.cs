using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Learning.Application.Distribution;

/// <summary>The refusals of giving a company its courses and days.</summary>
public static class DistributionErrors
{
    public static DomainError OperationOnly { get; } = new("learning.operation_only", "Acesso restrito à operação.", ErrorKind.Forbidden);

    public static DomainError CompanyNotFound { get; } = new("learning.company_not_found", "Empresa não encontrada.", ErrorKind.NotFound);

    public static DomainError TrainingNotPublished { get; } =
        new("learning.sipat_not_found", "Escolha um treinamento publicado desta empresa.", ErrorKind.NotFound);

    public static DomainError ProgramNotFound { get; } =
        new("learning.program_not_found", "O programa não foi encontrado.", ErrorKind.NotFound);

    public static DomainError CourseInvalid { get; } = new("learning.course_invalid", "Escolha um curso publicado com vídeos.");

    public static DomainError ActivitiesInvalid { get; } =
        new("learning.activity_invalid", "Revise os jogos e perguntas antes de associar este curso.");

    public static DomainError DayEmpty(string day) =>
        new("learning.program_day_empty",
            $"O dia \"{day}\" não tem vídeos. Abra o treinamento em Treinamentos, escolha um assunto para cada dia e salve.");

    public static DomainError DayVideoGone(string day) =>
        new("learning.program_video_invalid", $"Um vídeo do dia \"{day}\" não existe mais. Revise o programa.");
}
