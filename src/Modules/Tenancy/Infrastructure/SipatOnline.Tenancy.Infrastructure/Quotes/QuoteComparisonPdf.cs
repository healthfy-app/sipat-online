using PdfSharp.Drawing;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Tenancy.Application.Quotes;
using SipatOnline.Tenancy.Domain.Orders;

namespace SipatOnline.Tenancy.Infrastructure.Quotes;

/// <summary>
/// The page of the four plans side by side for the quote's bracket: their prices, what each one adds, and the quote's plan
/// marked. Rafael Palma sends his quotes like this (11/12/2026): the buyer asks for one plan, but the manager who approves
/// may choose a fuller one, and the prices are close. The same page the site draws (src/Site/src/quote/compare.ts).
/// </summary>
internal sealed class QuoteComparisonPdf(QuotePaper paper, QuoteSheet sheet)
{
    /// <summary>Each plan's column and the heights of the head, of the line over each plan's features and of a feature.</summary>
    private const double Column = 24, Head = 24, GroupHeight = 7, RowHeight = 5.8;

    private static readonly double First = QuotePaper.Right - PlanOfferWords.All.Count * Column;

    public void Draw()
    {
        paper.AddPage();
        var y = RunningHead();
        paper.Write("Compare os planos", QuotePaper.Left, y, new QuoteType(18, QuoteInk.Ink, true));
        y = paper.Paragraph(
            $"Os quatro planos para {sheet.People}, cada um uma SIPAT com {CompanyAccess.Days} dias de acesso à plataforma. O {sheet.Request.Plan}, em destaque, é o plano deste orçamento.",
            QuotePaper.Left, y + 6.5, QuotePaper.Width, new QuoteType(9, QuoteInk.Soft));
        Notes(Table(y + 4) + 7);
    }

    private static double Center(int index) => First + index * Column + Column / 2;

    private double RunningHead()
    {
        const double top = 14, x = QuotePaper.Left + 15;
        paper.Logo(QuotePaper.Left, top, 12);
        paper.Write(QuoteSheet.Issuer, x, top + 5.3, new QuoteType(11, QuoteInk.Ink, true));
        paper.Write(QuoteSheet.Offer, x, top + 9.7, new QuoteType(7.5, QuoteInk.Muted));
        paper.Write(sheet.Title, QuotePaper.Right, top + 5.3, new QuoteType(8.5, QuoteInk.Soft, true), XStringFormats.BaseLineRight);
        paper.PairRight(QuoteSheet.ValidLabel, sheet.ValidUntil, top + 9.7, new QuoteType(7.5, QuoteInk.Brand, true));
        paper.Rule(top + 17);
        return top + 30;
    }

    private double Table(double y)
    {
        var offers = PlanOfferWords.All;
        var rows = offers.Sum(offer => offer.Features.Count);
        var chosen = (int)sheet.Request.Plan;
        paper.Block(First + chosen * Column + 0.6, y, Column - 1.2, Head + offers.Count * GroupHeight + rows * RowHeight + 2, 2, QuoteInk.Mint);
        paper.Write($"Valor para {sheet.People}", QuotePaper.Left, y + 20.5, new QuoteType(8.5, QuoteInk.Soft, true));
        for (var index = 0; index < offers.Count; index++) PlanHead(offers[index].Plan, index, y, index == chosen, index == offers.Count - 1);

        y += Head;
        paper.Rule(y);
        for (var from = 0; from < offers.Count; from++) y = Features(offers[from], from, y, offers.Count);
        return y;
    }

    /// <summary>The plan's metal, name and price, the whole head a link to its checkout with the bracket chosen.</summary>
    private void PlanHead(CompanyPlan plan, int index, double y, bool chosen, bool last)
    {
        var x = Center(index);
        if (chosen) paper.Label("Orçado", x, y + 4.8, XStringFormats.BaseLineCenter);
        else if (last) paper.Write("MAIS COMPLETO", x, y + 4.8, new QuoteType(6, QuoteInk.Muted, true), XStringFormats.BaseLineCenter);
        paper.Metal(plan, x, y + 9, 1.8);
        paper.Write($"{plan}", x, y + 15.5, new QuoteType(10, QuoteInk.Ink, true), XStringFormats.BaseLineCenter);
        var price = PlanPrices.Of(plan, sheet.Request.People) is { } found ? QuoteSheet.Money(found.Value) : "Sob consulta";
        paper.Write(price, x, y + 20.5, new QuoteType(9, chosen ? QuoteInk.Brand : QuoteInk.Ink, true), XStringFormats.BaseLineCenter);
        paper.Area(First + index * Column, y, Column, Head, sheet.BuyPage(plan));
    }

    /// <summary>What a plan adds, a row each, checked in that plan and in the fuller ones.</summary>
    private double Features(PlanOffer offer, int from, double y, int plans)
    {
        var heading = from == 0 ? "Em todos os planos" : from == plans - 1 ? $"Só no {offer.Plan}" : $"A partir do {offer.Plan}";
        paper.Label(heading, QuotePaper.Left + 1, y + 5);
        y += GroupHeight;
        foreach (var feature in offer.Features)
        {
            paper.Write(feature, QuotePaper.Left + 1, y + 4, new QuoteType(8.5, QuoteInk.Ink));
            for (var index = 0; index < plans; index++)
            {
                if (index >= from) paper.Check(Center(index) - 1.3, y + 4.2);
                else paper.Dash(Center(index), y + 2.9);
            }

            y += RowHeight;
            paper.Rule(y, QuoteInk.Faint, 0.2);
        }

        return y;
    }

    private void Notes(double y)
    {
        var type = new QuoteType(8.5, QuoteInk.Soft);
        y = paper.Paragraph("Todos os planos abrem no navegador do celular e do computador, sem instalar aplicativo.", QuotePaper.Left, y, QuotePaper.Width, type) + 1;
        paper.Paragraph(
            $"Valores para uma SIPAT de {sheet.People}, com {CompanyAccess.Days} dias de acesso, válidos até {sheet.ValidUntil}. Para ficar com outro plano, clique no nome dele na tabela ou fale com a gente: {sheet.Contacts}.",
            QuotePaper.Left, y, QuotePaper.Width, type);
    }
}
