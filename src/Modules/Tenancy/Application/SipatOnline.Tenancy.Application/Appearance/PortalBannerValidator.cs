using SipatOnline.Tenancy.Domain.Appearance;

namespace SipatOnline.Tenancy.Application.Appearance;

/// <summary>Valida o banner de entrada do portal: PNG, JPEG ou WebP dentro do limite, conferindo a assinatura do arquivo.</summary>
public static class PortalBannerValidator
{
    /// <summary>Devolve o tipo de conteúdo detectado ou nulo se o arquivo não for uma imagem aceita.</summary>
    public static string? DetectContentType(byte[] data)
    {
        if (data.Length is < 16 or > TenantImageLimits.BannerMaximumBytes) return null;
        if (data.AsSpan(0, 8).SequenceEqual(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 })) return "image/png";
        if (data[0] == 0xFF && data[1] == 0xD8 && data[2] == 0xFF) return "image/jpeg";
        if (data.AsSpan(0, 4).SequenceEqual("RIFF"u8) && data.AsSpan(8, 4).SequenceEqual("WEBP"u8)) return "image/webp";
        return null;
    }
}
