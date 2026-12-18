using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Tenancy.Application.Partners;

/// <summary>Every refusal about partners: a panel asked from outside a partner is a page that is not there.</summary>
public static class PartnerErrors
{
    public static DomainError PanelNotFound { get; } = new("partner.panel.not_found", "Página não encontrada.", ErrorKind.NotFound);

    public static DomainError PartnerNotFound { get; } = new("partner.not_found", "O parceiro não foi encontrado.", ErrorKind.NotFound);

    public static DomainError CompanyNotFound { get; } = new("partner.company.not_found", "A empresa não foi encontrada.", ErrorKind.NotFound);

    public static DomainError Forbidden { get; } =
        new("partner.forbidden", "Somente a operação cuida dos parceiros.", ErrorKind.Forbidden);

    public static DomainError ManagerInvalid { get; } =
        new("partner.manager.invalid", "Informe nome, login e uma senha de pelo menos 8 caracteres para o gestor.");
}
