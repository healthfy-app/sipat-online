using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Learning.Application.Catalog;

/// <summary>The errors the catalog's use cases share.</summary>
public static class CatalogErrors
{
    public const string VideoTypeInvalidCode = "learning.platform_course.video_type_invalid";
    public const string VideoTypeInvalidMessage = "Envie um vídeo MP4 ou WebM.";
    public const string VideoSizeInvalidCode = "learning.platform_course.video_size_invalid";
    public const string VideoSizeInvalidMessage = "O vídeo deve ter entre 1 byte e 2 GB.";
    public const string UploadNotFoundCode = "learning.platform_course.upload_not_found";
    public const string UploadNotFoundMessage = "O envio não foi encontrado. Envie o vídeo de novo.";

    public static DomainError Forbidden { get; } = new(
        "learning.platform_course.forbidden",
        "Somente a operação global pode gerenciar o catálogo de cursos.");

    public static Result<T> Failure<T>(string code, string message)
        where T : notnull =>
        Result<T>.Failure(new DomainError(code, message));

    public static Result<T> CourseNotFound<T>()
        where T : notnull =>
        Failure<T>("learning.platform_course.not_found", "O curso não foi encontrado.");

    public static Result<T> UploadNotFound<T>()
        where T : notnull =>
        Failure<T>(UploadNotFoundCode, UploadNotFoundMessage);

    public static Result<T> ActorRequired<T>()
        where T : notnull =>
        Failure<T>("learning.platform_course.actor_required", "Não foi possível identificar o operador da plataforma.");

    public static Result<T> VideoTitleInvalid<T>()
        where T : notnull =>
        Failure<T>("learning.platform_course.video_title_invalid", "O título do vídeo deve ter entre 1 e 200 caracteres.");
}
