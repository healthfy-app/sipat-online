using SipatOnline.Tenancy.Application.Orders;

namespace SipatOnline.Tenancy.Infrastructure.Orders;

/// <summary>Who the boleto is in the name of, in the form PicPay takes.</summary>
internal sealed record PicPayBoletoPayer(string Name, string Document)
{
    private const int Shortest = 3;
    private const int Longest = 50;

    public static PicPayBoletoPayer Of(SiteBuyer buyer)
    {
        var name = PicPayCustomer.NameOf(buyer.Company, Longest);
        // a company may have two letters for a name, or none that PicPay takes
        return new PicPayBoletoPayer(name.Length >= Shortest ? name : $"Empresa {name}".TrimEnd(), buyer.Cnpj);
    }
}
