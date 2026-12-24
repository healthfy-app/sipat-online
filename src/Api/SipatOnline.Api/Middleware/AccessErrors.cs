using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Api.Middleware;

/// <summary>What the door of the API answers to a request at the wrong address, or inside a company it may not enter.</summary>
internal static class AccessErrors
{
    /// <summary>An address of nobody, a company that is turned off, or a door that does not exist there: one answer for all.</summary>
    public static DomainError CompanyNotFound { get; } =
        new("access.company_not_found", "Empresa não encontrada.", ErrorKind.NotFound);

    /// <summary>The operation asked for what only exists inside a company, without saying which.</summary>
    public static DomainError CompanyNotChosen { get; } =
        new("access.company_not_chosen", "Selecione uma empresa para administrar.", ErrorKind.Forbidden);

    public static DomainError CompanyDenied { get; } =
        new("access.company_denied", "Contexto de empresa não autorizado.", ErrorKind.Forbidden);

    public static DomainError SessionOfAnotherCompany { get; } =
        new("access.session_of_another_company", "A sessão não pertence a esta empresa.", ErrorKind.Forbidden);

    public static DomainError PartnerViewDenied { get; } =
        new("access.partner_view_denied", "Visão de parceiro não autorizada.", ErrorKind.Forbidden);

    public static DomainError AntiforgeryInvalid { get; } =
        new("access.antiforgery_invalid", "Token antifalsificação inválido.");
}
