using Microsoft.Extensions.Options;
using PdfSharp.Pdf.IO;
using SipatOnline.BuildingBlocks.Application.Plans;
using SipatOnline.Infrastructure;
using SipatOnline.Infrastructure.Configuration;
using SipatOnline.Tenancy.Application.Orders;
using SipatOnline.Tenancy.Application.Quotes;
using SipatOnline.Tenancy.Infrastructure.Adapters;
using SipatOnline.Tenancy.Infrastructure.Mail;
using SipatOnline.Tenancy.Infrastructure.Quotes;

namespace SipatOnline.IntegrationTests;

/// <summary>The quote the server draws for the e-mail. Needs no database and no network.</summary>
public sealed class QuotePdfTests
{
    /// <summary>The fullest plan with the longest names still has the quote on one page and the four plans on the other.</summary>
    [Theory]
    [InlineData(CompanyPlan.Bronze, false)]
    [InlineData(CompanyPlan.Diamante, true)]
    public void The_quote_is_two_pages(CompanyPlan plan, bool boleto)
    {
        var pdf = Render(plan, boleto);
        if (Environment.GetEnvironmentVariable("PDF_SAMPLE_DIR") is { Length: > 0 } folder) File.WriteAllBytes(Path.Combine(folder, $"orcamento-{plan}.pdf"), pdf);

        using var read = PdfReader.Open(new MemoryStream(pdf), PdfDocumentOpenMode.Import);
        Assert.Equal(2, read.PageCount);
        Assert.Equal("SIPAT Online", read.Info.Author);
    }

    private static byte[] Render(CompanyPlan plan, bool boleto)
    {
        var options = Options.Create(new SiteMailOptions { SiteUrl = "https://sipat.test" });
        var tenant = Options.Create(new TenantRuntimeOptions());
        var desk = new SiteMailDesk(Options.Create(new QuoteMailOptions { To = "contato@sipat.test" }), options, new SiteAddress(options, tenant), new PortalAddresses(tenant));
        var request = new QuoteRequest(Guid.CreateVersion7(), new DateTimeOffset(2026, 12, 14, 18, 30, 0, TimeSpan.Zero), "Antônio João Conceição Magalhães", "compras@companhiabrasileira.test",
            "Companhia Brasileira de Distribuição, Mineração e Siderurgia do Vale do Paraíba Ltda", "11.222.333/0001-81", plan, 2000, PlanPrices.Of(plan, 2000)!.Value.Value,
            $"20261214-{plan.ToString().ToUpperInvariant()}-2000-K7M", "email", "planos");
        return new QuotePdf(desk, options).Render(request, new PaymentsState(true, false, Boleto: boleto));
    }
}
