using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Domain.Catalog;

namespace SipatOnline.Learning.Application.Videos;

/// <summary>The refusals of the library's videos: sending, registering, watching and deleting one.</summary>
public static class VideoErrors
{
    public static DomainError NotFound { get; } =
        new("learning.platform_course.video_not_found", "O vídeo não foi encontrado.", ErrorKind.NotFound);

    /// <summary>A change to many videos with more of them, or of what comes in or leaves, than a library has.</summary>
    public static DomainError TooManyAtOnce { get; } =
        new("learning.platform_course.too_many_videos", $"Escolha no máximo {BulkVideoChange.MaximumIds} itens de cada vez.");

    /// <summary>The form came without the video.</summary>
    public static DomainError FileRequired { get; } =
        new("learning.platform_course.video_file_required", "Selecione um arquivo de vídeo.");

    /// <summary>The form came without how long the video is.</summary>
    public static DomainError DurationRequired { get; } =
        new("learning.platform_course.video_duration_required", "Informe a duração do vídeo em milissegundos.");

    public static DomainError TitleInvalid { get; } =
        new("learning.platform_course.video_title_invalid", $"O título do vídeo deve ter entre 1 e {VideoTitle.MaximumLength} caracteres.");

    public static DomainError DurationInvalid { get; } =
        new("learning.platform_course.video_duration_invalid",
            $"A duração do vídeo deve estar entre 1 milissegundo e {VideoUploadRules.MaximumHours} horas.");

    public static DomainError TypeInvalid { get; } =
        new("learning.platform_course.video_type_invalid", "Envie um vídeo MP4 ou WebM.");

    public static DomainError SizeInvalid { get; } =
        new("learning.platform_course.video_size_invalid", $"O vídeo deve ter entre 1 byte e {SizeWords.Of(VideoUploadRules.MaximumSizeBytes)}.");

    /// <summary>More arrived than was said, past the limit.</summary>
    public static DomainError TooLong { get; } =
        new("learning.platform_course.video_size_invalid", $"O vídeo excede o limite de {SizeWords.Of(VideoUploadRules.MaximumSizeBytes)}.");

    public static DomainError ContentInvalid { get; } =
        new("learning.platform_course.video_content_invalid", "O arquivo não corresponde ao formato de vídeo informado.");

    public static DomainError Processing { get; } =
        new("learning.platform_course.video_processing", "O vídeo ainda está sendo preparado.", ErrorKind.Conflict);

    public static DomainError Failed { get; } =
        new("learning.platform_course.video_failed", "A conversão deste vídeo falhou. Envie o arquivo de novo.", ErrorKind.Conflict);

    public static DomainError Uploading { get; } =
        new("learning.platform_course.video_uploading", "O vídeo ainda está sendo enviado.");

    public static DomainError UploadNotFound { get; } =
        new("learning.platform_course.upload_not_found", "O envio não foi encontrado. Envie o vídeo de novo.", ErrorKind.NotFound);

    public static DomainError UploadAlreadyCompleted { get; } =
        new("learning.platform_course.upload_already_completed", "Este envio já foi concluído.", ErrorKind.Conflict);

    public static DomainError UploadPartsInvalid { get; } =
        new("learning.platform_course.upload_parts_invalid", "As partes pedidas para o envio são inválidas.");

    public static DomainError StorageUnconfigured { get; } =
        new("learning.platform_course.storage_unconfigured",
            "O armazenamento de vídeos do catálogo não está configurado neste ambiente.", ErrorKind.Unavailable);

    public static DomainError ConversionUnconfigured { get; } =
        new("learning.platform_course.storage_unconfigured",
            "A pasta de conversão de vídeos não está configurada neste ambiente.", ErrorKind.Unavailable);

    public static DomainError ExternalProviderInvalid { get; } =
        new("learning.catalog.external_provider_invalid", "Escolha YouTube ou Vimeo.");

    public static DomainError ExternalLinkInvalid { get; } =
        new("learning.catalog.external_link_invalid", "Não reconhecemos este link. Cole o endereço do vídeo no YouTube ou no Vimeo.");

    /// <summary>A new name for a video already in the library, from its card.</summary>
    public static DomainError NameInvalid { get; } =
        new("company_videos.title_invalid", $"O nome do vídeo deve ter entre 1 e {VideoTitle.MaximumLength} caracteres.");

    public static DomainError PictureSizeInvalid { get; } =
        new("video.thumbnail_size_invalid", $"Escolha uma imagem de até {SizeWords.Of(CoverImageRules.MaximumSizeBytes)}.");

    public static DomainError PictureContentInvalid { get; } =
        new("video.thumbnail_content_invalid", "Envie uma imagem PNG, JPEG ou WebP.");

    public static DomainError PictureNotFound { get; } =
        new("video.thumbnail_not_found", "Este vídeo não tem imagem.", ErrorKind.NotFound);

    /// <summary>A version, subtitles or a dub the video does not have: whoever plays it goes on without that file.</summary>
    public static DomainError FileNotMade { get; } =
        new("learning.platform_course.video_file_not_made", "Este vídeo não tem este arquivo.", ErrorKind.NotFound);

    /// <summary>The video should have the file, and the storage does not.</summary>
    public static DomainError FileMissing { get; } =
        new("learning.platform_course.video_file_missing", "O arquivo do vídeo não está disponível no armazenamento.", ErrorKind.Unavailable);

    /// <param name="where">The places that still have it, in words (<see cref="VideoWords.Places"/>).</param>
    public static DomainError InUse(string where) =>
        new("learning.platform_course.video_in_use",
            $"Este vídeo ainda está em uso ({where}). Tire-o de lá antes de excluir.", ErrorKind.Conflict);
}
