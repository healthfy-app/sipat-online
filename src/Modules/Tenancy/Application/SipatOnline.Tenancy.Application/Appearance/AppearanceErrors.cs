using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Tenancy.Domain.Appearance;

namespace SipatOnline.Tenancy.Application.Appearance;

/// <summary>Why a company's look was not changed, with the sizes taken from <see cref="TenantImageLimits"/>.</summary>
public static class AppearanceErrors
{
    // first: the properties below use them as they start
    private static readonly string LogoSize = SizeWords.Of(TenantImageLimits.LogoMaximumBytes);

    // "1,5 MB": SizeWords only says round numbers
    private static readonly string BannerSize = string.Create(
        Portuguese.Culture, $"{TenantImageLimits.BannerMaximumBytes / 1_000_000m:0.#} MB");

    public static DomainError Forbidden { get; } = new(
        "tenant.appearance.forbidden", "Você não tem permissão para alterar a aparência da empresa.", ErrorKind.Forbidden);

    public static DomainError LogoOrRemove { get; } = new("tenant.appearance.logo_conflict", "Escolha entre enviar uma logo ou remover a atual.");

    public static DomainError LogoTooLarge { get; } = new(
        "tenant.appearance.logo_too_large", $"Envie uma logo PNG de até {LogoSize}.", ErrorKind.TooLarge);

    public static DomainError LogoUnreadable { get; } = new("tenant.appearance.logo_unreadable", "O arquivo da logo não é válido.");

    public static DomainError LogoInvalid { get; } = new(
        "tenant.appearance.logo_invalid",
        $"Envie um PNG válido de até {LogoSize} e {TenantImageLimits.LogoMaximumPixels} × {TenantImageLimits.LogoMaximumPixels} pixels.");

    public static DomainError BannerOrRemove { get; } = new("tenant.appearance.banner_conflict", "Escolha entre enviar um banner ou remover o atual.");

    public static DomainError BannerUnreadable { get; } = new("tenant.appearance.banner_unreadable", "O arquivo do banner não é válido.");

    public static DomainError BannerTooLarge { get; } = new(
        "tenant.appearance.banner_too_large", $"Envie um banner de até {BannerSize}.", ErrorKind.TooLarge);

    public static DomainError BannerInvalid { get; } = new(
        "tenant.appearance.banner_invalid", $"Envie um banner em PNG, JPEG ou WebP de até {BannerSize}.");

    public static DomainError NotFound { get; } = new("tenant.appearance.not_found", "A empresa não foi encontrada.", ErrorKind.NotFound);
}
