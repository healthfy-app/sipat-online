using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Learning.Application.CompanyTrainings;

/// <summary>The refusals of a company's training in the video editor.</summary>
public static class CompanyTrainingErrors
{
    /// <summary>A coordinator sees what also reaches others, and does not change it.</summary>
    public static DomainError NotTheirs { get; } =
        new("sipat.forbidden", "Este treinamento também é de outras unidades: quem o altera é o administrador da empresa.", ErrorKind.Forbidden);

    public static DomainError VideoNotAllowed { get; } =
        new("sipat.subject_not_allowed", "Um dos vídeos não está disponível para a sua empresa.");
}
