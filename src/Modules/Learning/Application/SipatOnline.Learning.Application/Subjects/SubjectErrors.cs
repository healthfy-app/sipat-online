using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Domain.Catalog;

namespace SipatOnline.Learning.Application.Subjects;

/// <summary>The refusals of the list of assuntos, and of putting them on the videos and games.</summary>
public static class SubjectErrors
{
    public static DomainError NameRequired { get; } = new("catalog.subject_name_required", "Escreva o nome do assunto.");

    public static DomainError NameTooLong { get; } =
        new("catalog.subject_name_too_long", $"O nome do assunto pode ter até {SubjectName.MaximumLength} letras.");

    /// <summary>One of the assuntos chosen is not on the list.</summary>
    public static DomainError NotListed { get; } = new("catalog.subject_not_found", "Um dos assuntos não foi encontrado.");

    /// <summary>The assunto to delete is already gone.</summary>
    public static DomainError NotFound { get; } = new("catalog.subject_not_found", "O assunto não foi encontrado.", ErrorKind.NotFound);
}
