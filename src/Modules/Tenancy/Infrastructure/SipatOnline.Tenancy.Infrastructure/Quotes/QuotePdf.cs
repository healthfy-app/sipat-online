using System.Globalization;
using Microsoft.Extensions.Options;
using PdfSharp.Drawing;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Tenancy.Application.Mail;
using SipatOnline.Tenancy.Application.Orders;
using SipatOnline.Tenancy.Application.Quotes;
using SipatOnline.Tenancy.Domain.Orders;
using SipatOnline.Tenancy.Infrastructure.Mail;

namespace SipatOnline.Tenancy.Infrastructure.Quotes;

/// <summary>
/// The quote that goes attached to the e-mail: the same document the site draws for "Baixar o PDF" (src/Site/src/quote/pdf.ts),
/// with the letterhead, the plan and its total, what it includes, the terms and how to buy, and then the four plans side
/// by side. A change in one of the two drawings is a change in the other.
/// </summary>
public sealed class QuotePdf(ISiteMailDesk desk, IOptions<SiteMailOptions> options) : IQuoteDocument
{
    private const double Left = QuotePaper.Left, Right = QuotePaper.Right, Width = QuotePaper.Width;

    private static readonly QuoteType Heading = new(11, QuoteInk.Ink, true);

    public byte[] Render(QuoteRequest request, PaymentsState ways)
    {
        var sheet = new QuoteSheet(request, request.RequestedAt.ToOffset(Brasilia.Offset), OrderWords.Listed(ways), desk.Site, desk.Answers,
            options.Value.WhatsappNumber, plan => desk.BuyPage(plan.ToString(), request.People));
        using var paper = new QuotePaper($"Orçamento {QuoteSheet.Issuer} {request.Number}", $"Plano {request.Plan}, {sheet.People}");
        var y = Letterhead(paper, sheet);
        y = Recipient(paper, request, y);
        y = Item(paper, sheet, y);
        y = paper.Room(y, 10 + (PlanOfferWords.Included(request.Plan).Count + 1) / 2 * 5.6);
        var (page, heading) = (paper.Page, y);
        y = Features(paper, request.Plan, y);
        y = Terms(paper, sheet, ways, y);
        HowToBuy(paper, sheet, y);
        new QuoteComparisonPdf(paper, sheet).Draw();
        var comparison = paper.Page;
        paper.Turn(page);
        paper.Pointer($"Compare com os outros planos na página {comparison}", heading, new QuoteType(8.5, QuoteInk.Brand, true), comparison);
        Footer(paper, sheet);
        return paper.Save();
    }

    /// <summary>The logo and who issues the quote on the left; on the right what the document is, its number and its dates.</summary>
    private double Letterhead(QuotePaper paper, QuoteSheet sheet)
    {
        const double top = 16, size = 22, x = Left + size + 5;
        paper.Logo(Left, top, size);
        paper.Write(QuoteSheet.Issuer, x, top + 6.5, new QuoteType(15, QuoteInk.Ink, true));
        paper.Write(QuoteSheet.Offer, x, top + 11.5, new QuoteType(8.5, QuoteInk.Soft));
        var line = top + 16;
        string[] issuer = [.. options.Value.LegalLine.Split(" · "), $"{sheet.Mail} · WhatsApp {sheet.Whatsapp}", sheet.Host];
        foreach (var text in issuer) line = paper.Paragraph(text, x, line, 80, new QuoteType(8, QuoteInk.Muted));
        paper.Write("Orçamento", Right, top + 7.5, new QuoteType(22, QuoteInk.Ink, true), XStringFormats.BaseLineRight);
        paper.Write($"Nº {sheet.Request.Number}", Right, top + 13.5, new QuoteType(9, QuoteInk.Soft, true), XStringFormats.BaseLineRight);
        paper.PairRight("Emitido em", sheet.IssuedOn, top + 18.5, new QuoteType(8.5, QuoteInk.Ink, true));
        paper.PairRight(QuoteSheet.ValidLabel, sheet.ValidUntil, top + 22.5, new QuoteType(8.5, QuoteInk.Brand, true));
        var end = Math.Max(top + 29, line + 1.5);
        paper.Rule(end);
        return end + 8;
    }

    /// <summary>To whom: the company in bold when it was given, then its CNPJ, who it is for and the e-mail on one line.</summary>
    private static double Recipient(QuotePaper paper, QuoteRequest request, double y)
    {
        List<string> lines = [$"A/C {request.Name}", request.Email];
        if (request.Cnpj is { } cnpj) lines.Insert(0, $"CNPJ {cnpj}");
        if (request.Company is { } company) lines.Insert(0, company);
        paper.Label("Para", Left, y);
        var next = paper.Paragraph(lines[0], Left, y + 5.5, Width, new QuoteType(10.5, QuoteInk.Ink, true));
        next = paper.Paragraph(string.Join(" · ", lines.Skip(1)), Left, next - 0.6, Width, new QuoteType(8.5, QuoteInk.Soft));
        return next + 5;
    }

    /// <summary>The plan in a table, as a purchasing department reads an item, and the total in a box, with its value in words.</summary>
    private static double Item(QuotePaper paper, QuoteSheet sheet, double y)
    {
        const double people = Right - 44, price = Right - 4, text = Left + 9.5;
        var request = sheet.Request;
        paper.Block(Left, y, Width, 7.5, 1.5, QuoteInk.Mint);
        paper.Label("Descrição", Left + 4, y + 4.9);
        paper.Label("Pessoas", people, y + 4.9, XStringFormats.BaseLineRight);
        paper.Label("Valor", price, y + 4.9, XStringFormats.BaseLineRight);
        var line = y + 14.5;
        paper.Metal(request.Plan, Left + 5.6, line - 1.4, 1.6);
        paper.Write($"Plano {request.Plan}", text, line, Heading);
        paper.Write($"até {QuoteSheet.Number(request.People)}", people, line, new QuoteType(10, QuoteInk.Ink), XStringFormats.BaseLineRight);
        paper.Write(QuoteSheet.Money(request.Value), price, line, new QuoteType(10.5, QuoteInk.Ink, true), XStringFormats.BaseLineRight);
        y = paper.Paragraph($"SIPAT Online para {sheet.People}, com {CompanyAccess.Days} dias de acesso à plataforma. {PlanOfferWords.Of(request.Plan).Pitch}",
            text, line + 4.8, people - 28 - text, new QuoteType(8.5, QuoteInk.Soft)) + 0.5;
        paper.Rule(y);
        const double width = 82, height = 18, x = Right - width;
        y += 4;
        paper.Block(x, y, width, height, 2, QuoteInk.Mint);
        paper.Write("Total", x + 5, y + 8.6, new QuoteType(9.5, QuoteInk.Soft, true));
        paper.Write(QuoteSheet.Money(request.Value), price, y + 8.6, new QuoteType(17, QuoteInk.Brand, true), XStringFormats.BaseLineRight);
        paper.Write(MoneyInWords.Of(request.Value), price, y + 13.9, new QuoteType(7.5, QuoteInk.Muted), XStringFormats.BaseLineRight);
        return y + height + 9;
    }

    /// <summary>Everything the plan includes, checked, in two columns.</summary>
    private static double Features(QuotePaper paper, CompanyPlan plan, double y)
    {
        const double gap = 8, column = (Width - gap) / 2;
        var items = PlanOfferWords.Included(plan);
        paper.Write($"O que o plano {plan} inclui", Left, y, Heading);
        var end = y;
        var x = Left;
        foreach (var half in items.Chunk((items.Count + 1) / 2))
        {
            var line = y + 7;
            foreach (var text in half)
            {
                paper.Check(x + 0.3, line);
                line = paper.Paragraph(text, x + 5, line, column - 5, new QuoteType(9, QuoteInk.Ink)) + 1.3;
            }

            end = Math.Max(end, line);
            x += column + gap;
        }

        return end + 4;
    }

    /// <summary>The terms, one to a row, between hairlines, as the checkout states them.</summary>
    private static double Terms(QuotePaper paper, QuoteSheet sheet, PaymentsState ways, double y)
    {
        (string Name, string Text)[] terms =
        [
            ("Pagamento", $"À vista, com {sheet.Ways}."),
            ("Liberação", ways.Boleto
                ? "Com Pix ou cartão, em segundos, com o link no seu e-mail. Com boleto, assim que a nossa equipe liberar."
                : "O link para criar o acesso chega por e-mail assim que o pagamento é confirmado, em geral em segundos."),
            ("Validade", $"Este orçamento vale até {sheet.ValidUntil}."),
        ];
        y = paper.Room(y, 28);
        paper.Write("Condições", Left, y, Heading);
        y += 2;
        for (var index = 0; index < terms.Length; index++)
        {
            if (index > 0) paper.Rule(y, 0.2);
            var line = y + 4.8;
            paper.Write(terms[index].Name, Left, line, new QuoteType(8.5, QuoteInk.Ink, true));
            y = paper.Paragraph(terms[index].Text, Left + 24, line, Width - 24, new QuoteType(8.5, QuoteInk.Soft)) - QuotePaper.LineOf(8.5) + 2.6;
        }

        return y + 6;
    }

    /// <summary>How to buy, above the footer: three steps, the checkout with this plan and this bracket chosen, its QR code and the contacts.</summary>
    private static void HowToBuy(QuotePaper paper, QuoteSheet sheet, double y)
    {
        const double height = 35, code = 24, tile = code + 5, tileX = Right - 5 - tile, x = Left + 6;
        y = Math.Max(paper.Room(y, height), QuotePaper.Bottom - height);
        var address = sheet.BuyPage(sheet.Request.Plan);
        paper.Block(Left, y, Width, height, 3, QuoteInk.Mint);
        var tileY = y + (height - tile) / 2;
        paper.Block(tileX, tileY, tile, tile, 1.5, QuoteInk.White);
        paper.QrCode(address, tileX + 2.5, tileY + 2.5, code);
        paper.Write("Como contratar", x, y + 8.5, Heading);
        string[] steps = ["Aponte a câmera para o código ou abra o link", "O plano e a faixa já vêm escolhidos",
            $"Pague com {sheet.Ways.Replace(" de crédito", string.Empty, StringComparison.Ordinal)}"];
        var step = (tileX - 6 - x) / steps.Length;
        for (var index = 0; index < steps.Length; index++)
        {
            paper.Badge(index + 1, x + index * step + 2.2, y + 14.8);
            paper.Paragraph(steps[index], x + index * step + 6.5, y + 15.7, step - 9, new QuoteType(8, QuoteInk.Soft));
        }

        paper.Link(QuoteSheet.Bare(address), x, y + 26, new QuoteType(8.5, QuoteInk.Brand, true), address);
        paper.Write($"Dúvidas? {sheet.Contacts}", x, y + 30.5, new QuoteType(8, QuoteInk.Muted));
    }

    private void Footer(QuotePaper paper, QuoteSheet sheet)
    {
        var small = new QuoteType(7, QuoteInk.Muted);
        var time = sheet.Issued.ToString("HH:mm", CultureInfo.InvariantCulture);
        for (var page = 1; page <= paper.Pages; page++)
        {
            paper.Turn(page);
            paper.Rule(QuotePaper.Height - 15);
            paper.Write($"{sheet.Title} · gerado em {sheet.Host} em {sheet.IssuedOn}, às {time}", Left, QuotePaper.Height - 10, small);
            paper.Write($"{options.Value.LegalLine} · {options.Value.CompanyAddress}", Left, QuotePaper.Height - 6.5, new QuoteType(6.5, QuoteInk.Muted));
            paper.Write($"Página {page} de {paper.Pages}", Right, QuotePaper.Height - 10, small, XStringFormats.BaseLineRight);
        }
    }
}
