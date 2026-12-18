using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Tenancy.Domain.Tenants;

/// <summary>Every refusal of a company's own rules, with its code and its message, in one place.</summary>
public static class TenantErrors
{
    public static DomainError IdRequired { get; } = new("tenant.id.required", "O identificador interno da empresa é obrigatório.");

    public static DomainError CreatedAtRequired { get; } = new("tenant.created_at.required", "A data de criação da empresa é obrigatória.");

    public static DomainError BrandingRequired { get; } = new("tenant.branding.required", "A configuração visual da empresa é obrigatória.");

    public static DomainError Inactive { get; } = new("tenant.inactive", "Não é possível alterar uma empresa inativa.");

    public static DomainError KeyRequired { get; } = new("tenant.key.required", "O identificador da empresa é obrigatório.");

    public static DomainError KeyMalformed { get; } = new(
        "tenant.key.invalid",
        $"O identificador deve ter até {TenantKey.MaximumLength} caracteres e conter apenas letras, números e hífen.");

    public static DomainError KeyEdgesOrReserved { get; } = new(
        "tenant.key.invalid",
        "O identificador deve começar e terminar com uma letra ou número e não pode ser reservado.");

    public static DomainError NameRequired { get; } = new("tenant.name.required", "O nome da empresa é obrigatório.");

    public static DomainError NameTooLong { get; } = new(
        "tenant.name.maximum_length",
        $"O nome da empresa deve ter no máximo {TenantName.MaximumLength} caracteres.");

    public static DomainError LogoReferenceInvalid { get; } = new(
        "tenant.logo_reference.invalid",
        "A referência do logo deve ser uma URL HTTPS válida.");

    public static DomainError CustomDomainInvalid { get; } = new(
        "tenant.custom_domain.invalid",
        "O domínio personalizado deve ser um nome de host válido, sem protocolo ou caminho.");

    public static DomainError CnpjInvalid { get; } = new("tenant.cnpj.invalid", "O CNPJ não é válido.");

    public static DomainError NotAPartner { get; } = new("tenant.partner.not_a_partner", "A empresa só pode ser ligada a um parceiro.");

    public static DomainError PartnerCannotHavePartner { get; } = new("tenant.partner.of_partner", "Um parceiro não pode ser ligado a outro parceiro.");

    public static DomainError BrandColorInvalid { get; } = new("tenant.brand_color.invalid", "A cor deve estar no formato hexadecimal #RRGGBB.");
}
