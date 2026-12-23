using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Learning.Application.SipatPrograms;

/// <summary>The refusals of a ready program. Its days have their own (<see cref="Programs.ProgramDayErrors"/>).</summary>
public static class SipatProgramErrors
{
    public static DomainError NotFound { get; } =
        new("learning.program.not_found", "O programa não foi encontrado.", ErrorKind.NotFound);

    public static DomainError TitleInvalid { get; } =
        new("learning.program.title_invalid", "O nome do programa deve ter entre 1 e 200 caracteres.");
}
