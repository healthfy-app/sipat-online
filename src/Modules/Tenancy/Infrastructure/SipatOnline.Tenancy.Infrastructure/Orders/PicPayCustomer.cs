using System.Text;
using System.Text.RegularExpressions;
using SipatOnline.Tenancy.Application.Orders;

namespace SipatOnline.Tenancy.Infrastructure.Orders;

/// <summary>Who pays, in the forms PicPay takes: a dot in the company's name would have the whole charge refused.</summary>
internal sealed partial record PicPayCustomer(string Name, string Email, string DocumentType, string Document)
{
    private const int NameLength = 255;

    /// <summary>The buyer, or null when PicPay would not take it: a Pix does not need one.</summary>
    public static PicPayCustomer? Of(SiteBuyer buyer)
    {
        var name = NameOf(buyer.Company, NameLength);
        if (name.Length == 0 || !Address().IsMatch(buyer.Email)) return null;
        return new PicPayCustomer(name, buyer.Email, "CNPJ", buyer.Cnpj);
    }

    /// <summary>The name of a company with the characters PicPay takes, cut to a length.</summary>
    public static string NameOf(string company, int length)
    {
        var name = NotInAName().Replace(company.Normalize(NormalizationForm.FormC), " ").Trim();
        return name.Length <= length ? name : name[..length].TrimEnd();
    }

    [GeneratedRegex(@"[^\p{L}&0-9]+")]
    private static partial Regex NotInAName();

    [GeneratedRegex(@"^[a-zA-Z0-9._%+-]+@[a-zA-Z0-9.-]+\.[a-zA-Z]{2,}\z")]
    private static partial Regex Address();
}
