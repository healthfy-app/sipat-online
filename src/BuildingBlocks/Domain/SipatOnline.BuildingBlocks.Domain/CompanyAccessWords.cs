using System.Globalization;

namespace SipatOnline.BuildingBlocks.Domain;

/// <summary>What the people of a company read of its time of use.</summary>
public static class CompanyAccessWords
{
    /// <summary>At the login and on the closed screen, once the last open day is over.</summary>
    public static string Closed(DateOnly until, string company) =>
        $"A SIPAT da {company} terminou em {until.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture)}.";
}
