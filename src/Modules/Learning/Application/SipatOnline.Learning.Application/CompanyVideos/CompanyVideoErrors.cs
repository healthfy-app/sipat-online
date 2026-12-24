using SipatOnline.BuildingBlocks.Application.Plans;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Domain.Catalog;

namespace SipatOnline.Learning.Application.CompanyVideos;

/// <summary>The refusals of the videos a company sends itself.</summary>
public static class CompanyVideoErrors
{
    /// <summary>Another company's upload is answered the same way, so an id learned elsewhere says nothing.</summary>
    public static DomainError UploadNotFound { get; } =
        new("company_videos.upload_not_found", "Envio não encontrado. Envie o vídeo de novo.", ErrorKind.NotFound);

    public static DomainError PlanRequired { get; } =
        new PlanRefusal(PlanFeature.Videos, $"Enviar vídeos da própria empresa está disponível no plano {PlanFeatures.From(PlanFeature.Videos)}.");

    /// <summary>Said to who may accept them.</summary>
    public static DomainError TermsRequired { get; } =
        new("company_videos.terms_required", "Antes do primeiro envio, confirme que os vídeos são da sua empresa.", ErrorKind.Conflict);

    /// <summary>Said to a coordinator: only who administers the company accepts them.</summary>
    public static DomainError TermsRequiredOfAdministrator { get; } =
        new("company_videos.terms_required", "Antes do primeiro envio, o administrador da empresa precisa confirmar que os vídeos são dela.", ErrorKind.Conflict);

    /// <summary>A YouTube or Vimeo link the operation or another company had registered: it stays theirs, never taken over.</summary>
    public static DomainError LinkTaken { get; } =
        new("company_videos.link_taken", "Este vídeo já está cadastrado na plataforma e não pode ser adicionado de novo.", ErrorKind.Conflict);

    public static DomainError QuotaInvalid { get; } =
        new("company_videos.quota_invalid", $"O espaço deve ficar entre {CompanyVideoQuota.MinimumGigabytes} e {CompanyVideoQuota.MaximumGigabytes} GB.");

    /// <summary>One of the companies chosen for the videos is not there.</summary>
    public static DomainError CompanyNotListed { get; } = new("catalog.company_not_found", "Uma das empresas não foi encontrada.");

    public static DomainError QuotaExceeded(long usedBytes, long quotaBytes) =>
        new("company_videos.quota_exceeded",
            $"Não há espaço para este vídeo: a sua empresa usa {Gigabytes(usedBytes)} de {Gigabytes(quotaBytes)}. Exclua vídeos que não usa mais ou fale com a operação.",
            ErrorKind.Conflict);

    private static string Gigabytes(long bytes) => CompanyVideoQuota.InGigabytes(bytes).ToString("0.#", Portuguese.Culture) + " GB";
}
