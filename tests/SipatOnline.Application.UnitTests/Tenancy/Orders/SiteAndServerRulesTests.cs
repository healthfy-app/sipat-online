using System.Text.RegularExpressions;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Tenancy.Application.Orders;
using SipatOnline.Tenancy.Application.Quotes;
using SipatOnline.Tenancy.Domain.Quotes;
using SipatOnline.Tenancy.Domain.Tenants;

namespace SipatOnline.Application.UnitTests.Tenancy.Orders;

/// <summary>What the site's code repeats of the server's rules: changed in one of them only, it fails here.</summary>
public sealed class SiteAndServerRulesTests
{
    [Fact]
    public void The_site_reserves_the_addresses_the_server_does()
    {
        var reserved = Quoted(Regex.Match(Site("lib/address.ts"), @"reservedKeys = \[([^\]]*)\]").Groups[1].Value);
        var server = Quoted(Regex.Match(Source("src/Modules/Tenancy/Domain/SipatOnline.Tenancy.Domain/Tenants/TenantKey.cs"),
            @"ReservedValues[^{]*\{(?<names>[^}]*)\}").Groups["names"].Value, '"');

        // the operation's address is refused apart from the tenant key (PortalAddresses)
        Assert.Equal(server.Append("ops").Order(), reserved.Order());
        Assert.All(server, name => Assert.False(TenantKey.Create(name).IsSuccess));
    }

    [Fact]
    public void The_site_promises_the_days_of_access_the_server_gives()
    {
        var promised = Directory.EnumerateFiles(Folder("src/Site/src"), "*.ts*", SearchOption.AllDirectories)
            .SelectMany(file => Regex.Matches(File.ReadAllText(file), @"(\d+) dias de acesso").Select(match => match.Groups[1].Value))
            .ToList();

        Assert.NotEmpty(promised);
        Assert.All(promised, days => Assert.Equal($"{CompanyAccess.Days}", days));
    }

    [Fact]
    public void The_quote_holds_its_price_and_states_the_same_terms_on_both_sides()
    {
        var site = Site("quote/quote.ts");
        var server = Source("src/Modules/Tenancy/Infrastructure/SipatOnline.Tenancy.Infrastructure/Quotes/QuotePdf.cs");

        Assert.Contains($"export const validDays = {QuoteRequestRules.ValidDays};", site, StringComparison.Ordinal);
        string[] terms =
        [
            "Com Pix ou cartão, em segundos, com o link no seu e-mail. Com boleto, assim que a nossa equipe liberar.",
            "O link para criar o acesso chega por e-mail assim que o pagamento é confirmado, em geral em segundos.",
            "Este orçamento vale até ",
        ];
        Assert.All(terms, term =>
        {
            Assert.Contains(term, site, StringComparison.Ordinal);
            Assert.Contains(term, server, StringComparison.Ordinal);
        });
        Assert.Contains($"'À vista, com {OrderWords.Listed(new PaymentsState(true, false, true, true))}.'", site, StringComparison.Ordinal);
        Assert.Contains($"'À vista, com {OrderWords.Listed(new PaymentsState(true, false, true, false))}.'", site, StringComparison.Ordinal);
    }

    private static IReadOnlyList<string> Quoted(string list, char quote = '\'') =>
        [.. Regex.Matches(list, $"{quote}([a-z]+){quote}").Select(match => match.Groups[1].Value)];

    private static string Site(string file) => Source($"src/Site/src/{file}");

    private static string Source(string path) => File.ReadAllText(Path.Combine(Root(), path));

    private static string Folder(string path) => Path.Combine(Root(), path);

    private static string Root()
    {
        for (var folder = new DirectoryInfo(AppContext.BaseDirectory); folder is not null; folder = folder.Parent)
        {
            if (File.Exists(Path.Combine(folder.FullName, "SipatOnline.slnx"))) return folder.FullName;
        }

        throw new FileNotFoundException("SipatOnline.slnx is in no folder above the tests.");
    }
}
