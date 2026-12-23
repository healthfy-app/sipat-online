using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Domain.Programs;

namespace SipatOnline.Learning.Application.Catalog;

/// <summary>The refusals of a program and of the days it is made of.</summary>
public static class SipatProgramErrors
{
    public static DomainError NotFound { get; } =
        new("learning.program.not_found", "O programa não foi encontrado.", ErrorKind.NotFound);

    public static DomainError TitleInvalid { get; } =
        new("learning.program.title_invalid", "O nome do programa deve ter entre 1 e 200 caracteres.");

    public static DomainError DaysInvalid { get; } =
        new("learning.program.days_invalid", $"O treinamento precisa ter de 1 a {ProgramLimits.MaximumDays} dias.");

    public static DomainError DayTitleInvalid { get; } =
        new("learning.program.day_title_invalid",
            $"Cada dia precisa de um título de até {ProgramLimits.MaximumDayTitleLength} caracteres.");

    public static DomainError DayRepeated { get; } =
        new("learning.program.day_repeated", "Dois dias do programa têm o mesmo identificador.");

    public static DomainError SubjectInvalid(string day) =>
        new("learning.program.subject_invalid", $"O assunto do dia \"{day}\" pode ter até {ProgramLimits.MaximumSubjectLength} caracteres.");

    public static DomainError DayVideosInvalid(string day) =>
        new("learning.program.day_videos_invalid", $"O dia \"{day}\" precisa ter de 1 a {ProgramLimits.MaximumVideosPerDay} vídeos.");

    public static DomainError VideoRepeated(string day) =>
        new("learning.program.video_repeated", $"O dia \"{day}\" tem um vídeo repetido.");

    public static DomainError VideoNotFound(string day) =>
        new("learning.program.video_not_found", $"Um dos vídeos do dia \"{day}\" não existe mais.", ErrorKind.NotFound);

    public static DomainError VideoProcessing(string video) =>
        new("learning.program.video_processing", $"O vídeo \"{video}\" ainda está sendo preparado e não pode entrar num Dia.");

    public static DomainError DayGamesInvalid(string day) =>
        new("learning.program.day_games_invalid", $"O dia \"{day}\" pode ter até {ProgramLimits.MaximumGamesPerDay} jogos, sem repetir.");

    public static DomainError GameNotFound(string day) =>
        new("learning.program.game_not_found", $"Um dos jogos do dia \"{day}\" não existe mais.", ErrorKind.NotFound);
}
