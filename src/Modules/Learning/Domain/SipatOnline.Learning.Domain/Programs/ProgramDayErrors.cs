using System.Globalization;

using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Learning.Domain.Programs;

/// <summary>The refusals of the days of a training, or of a ready program.</summary>
public static class ProgramDayErrors
{
    public static DomainError CountInvalid { get; } =
        new("learning.program.days_invalid", $"O treinamento precisa ter de 1 a {ProgramLimits.MaximumDays} dias.");

    public static DomainError TitleInvalid { get; } =
        new("learning.program.day_title_invalid",
            $"Cada dia precisa de um título de até {ProgramLimits.MaximumDayTitleLength} caracteres.");

    public static DomainError Repeated { get; } =
        new("learning.program.day_repeated", "Dois dias do treinamento têm o mesmo identificador.");

    public static DomainError SubjectInvalid(string day) =>
        new("learning.program.subject_invalid", $"O assunto do dia \"{day}\" pode ter até {ProgramLimits.MaximumSubjectLength} caracteres.");

    public static DomainError VideosInvalid(string day) =>
        new("learning.program.day_videos_invalid", $"O dia \"{day}\" precisa ter de 1 a {ProgramLimits.MaximumVideosPerDay} vídeos.");

    public static DomainError VideoRepeated(string day) =>
        new("learning.program.video_repeated", $"O dia \"{day}\" tem um vídeo repetido.");

    public static DomainError VideoNotFound(string day) =>
        new("learning.program.video_not_found", $"Um dos vídeos do dia \"{day}\" não existe mais.", ErrorKind.NotFound);

    public static DomainError VideoProcessing(string video) =>
        new("learning.program.video_processing", $"O vídeo \"{video}\" ainda está sendo preparado e não pode entrar num Dia.");

    public static DomainError GamesInvalid(string day) =>
        new("learning.program.day_games_invalid", $"O dia \"{day}\" pode ter até {ProgramLimits.MaximumGamesPerDay} jogos, sem repetir.");

    public static DomainError GameNotFound(string day) =>
        new("learning.program.game_not_found", $"Um dos jogos do dia \"{day}\" não existe mais.", ErrorKind.NotFound);

    public static DomainError LimitBeforeLastDay { get; } =
        new("sipat.limit_before_last_day", "A data limite não pode ser antes do último dia do treinamento.");

    /// <summary>Something of a day that has not opened yet.</summary>
    public static DomainError Closed(DateOnly opensOn) =>
        new("learning.day_closed",
            $"Este dia abre em {opensOn.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture)}. Os dias que já abriram continuam disponíveis.", ErrorKind.Conflict);
}
