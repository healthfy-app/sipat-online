using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Learning.Application.Lessons;

/// <summary>The refusals of the files of a lesson: its video, picture, subtitles and dubbed sound.</summary>
public static class LessonMediaErrors
{
    public static DomainError LessonNotFound { get; } = new("learning.lesson_not_found", "O vídeo não foi encontrado.", ErrorKind.NotFound);

    public static DomainError NoPicture { get; } = new("learning.lesson_picture_not_found", "Este vídeo não tem imagem.", ErrorKind.NotFound);
}
