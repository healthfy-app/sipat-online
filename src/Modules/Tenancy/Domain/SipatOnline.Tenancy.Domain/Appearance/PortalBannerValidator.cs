using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Tenancy.Domain.Appearance;

/// <summary>Valida o banner de entrada do portal: PNG, JPEG ou WebP dentro do limite, conferindo a assinatura do arquivo.</summary>
public static class PortalBannerValidator
{
    /// <summary>Devolve o tipo de conteúdo detectado ou nulo se o arquivo não for uma imagem aceita.</summary>
    public static string? DetectContentType(byte[] data)
    {
        if (data.Length is < 16 or > TenantImageLimits.BannerMaximumBytes) return null;
        return PictureType.Of(data);
    }
}
