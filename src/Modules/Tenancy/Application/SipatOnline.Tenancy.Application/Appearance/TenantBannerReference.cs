namespace SipatOnline.Tenancy.Application.Appearance;

/// <summary>Endereço público do banner de entrada; o número no fim invalida o cache quando a imagem muda.</summary>
public static class TenantBannerReference
{
    public static string For(string companyKey, int dataLength) => $"/api/tenant/banner/{companyKey}?v={dataLength:x}";
}
