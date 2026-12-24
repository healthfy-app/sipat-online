using SipatOnline.Tenancy.Domain.Tenants;

namespace SipatOnline.Tenancy.Domain.Orders;

/// <summary>The sizes of what an order carries besides who bought it (ContactRules); the site's own form keeps inside them.</summary>
public static class SiteOrderRules
{
    public const int CnpjLength = Cnpj.Length;
    public const int ChargeIdLength = 80;
    public const int AddressLength = 500;
    public const int PixCodeLength = 1_000;
    public const int BoletoLineLength = 60;
}
