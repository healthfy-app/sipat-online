using System.Globalization;
using System.Text;
using SipatOnline.Tenancy.Application.Quotes;

namespace SipatOnline.Tenancy.Infrastructure.Quotes;

/// <summary>
/// The e-mail of a quote, as the commercial side reads it: "Fulano, da empresa tal, pediu orçamento para tantas pessoas,
/// no dia tal, hora tal" (Rafael Palma, 11/12/2026).
/// </summary>
public static class QuoteMailText
{
    private static readonly CultureInfo Brazil = CultureInfo.GetCultureInfo("pt-BR");

    public static string Subject(QuoteRequest request) =>
        $"Pedido de orçamento: {request.Name}{(request.Company is { } company ? $" ({company})" : string.Empty)} - {request.Plan}, até {People(request)} pessoas";

    public static string Body(QuoteRequest request, TimeSpan clockOffset)
    {
        var at = request.RequestedAt.ToOffset(clockOffset);
        var text = new StringBuilder()
            .AppendLine(CultureInfo.InvariantCulture,
                $"{request.Name}{(request.Company is { } company ? $", da empresa {company}," : string.Empty)} pediu um orçamento no site em {at.ToString("dd/MM/yyyy", Brazil)}, às {at.ToString("HH:mm", Brazil)} (horário de Brasília).")
            .AppendLine()
            .AppendLine(CultureInfo.InvariantCulture, $"Nome: {request.Name}")
            .AppendLine(CultureInfo.InvariantCulture, $"E-mail: {request.Email}")
            .AppendLine(CultureInfo.InvariantCulture, $"Empresa: {request.Company ?? "não informada"}")
            .AppendLine(CultureInfo.InvariantCulture, $"CNPJ: {request.Cnpj ?? "não informado"}")
            .AppendLine()
            .AppendLine(CultureInfo.InvariantCulture, $"Plano: {request.Plan}")
            .AppendLine(CultureInfo.InvariantCulture, $"Pessoas: até {People(request)}")
            .AppendLine(CultureInfo.InvariantCulture, $"Valor: {request.Value.ToString("C", Brazil)}")
            .AppendLine(CultureInfo.InvariantCulture, $"Número do orçamento: {request.Number}")
            .AppendLine(CultureInfo.InvariantCulture, $"Como saiu: {(request.Delivery == "email" ? "pediu para enviar por e-mail" : "baixou o PDF")}")
            .AppendLine(CultureInfo.InvariantCulture, $"Onde: {(request.Origin == "compra" ? "na tela de compra" : "nos planos da página inicial")}")
            .AppendLine()
            .AppendLine("Para responder, é só responder a este e-mail: a resposta vai para quem pediu.");
        return text.ToString();
    }

    private static string People(QuoteRequest request) => request.People.ToString("N0", Brazil);
}
