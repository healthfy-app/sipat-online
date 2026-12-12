using System.Globalization;
using System.Text;
using SipatOnline.Tenancy.Application.Orders;

namespace SipatOnline.Tenancy.Infrastructure.Orders;

/// <summary>What a paid order says by e-mail: to the buyer, the link to create the password; to SIPAT Online, that there is a sale.</summary>
public static class SiteOrderMailText
{
    private static readonly CultureInfo Brazil = CultureInfo.GetCultureInfo("pt-BR");

    public static string AccessSubject(SiteOrder order) => $"Pagamento confirmado: crie o acesso da {order.Buyer.Company}";

    /// <summary>The ticket goes after the #, which the browser sends to nobody.</summary>
    public static string AccessBody(SiteOrder order, string siteUrl, string ticket) => new StringBuilder()
        .AppendLine(CultureInfo.InvariantCulture, $"Olá, {order.Buyer.Name}.")
        .AppendLine()
        .AppendLine(CultureInfo.InvariantCulture, $"O pagamento do pedido {order.Number} foi confirmado.")
        .AppendLine("Falta um passo: crie a sua senha, e o portal da empresa entra no ar.")
        .AppendLine()
        .AppendLine(CultureInfo.InvariantCulture, $"{siteUrl.TrimEnd('/')}/pedido#{ticket}")
        .AppendLine()
        .AppendLine("Este link é só seu: quem o abre cria o acesso de administrador. Se você já criou a senha, é só entrar.")
        .AppendLine()
        .AppendLine(CultureInfo.InvariantCulture, $"Empresa: {order.Buyer.Company}")
        .AppendLine(CultureInfo.InvariantCulture, $"Usuário: {order.Buyer.Email}")
        .AppendLine(CultureInfo.InvariantCulture, $"Plano: {order.Plan}, até {order.People.ToString("N0", Brazil)} pessoas, uma SIPAT com 30 dias de acesso")
        .AppendLine(CultureInfo.InvariantCulture, $"Valor: {order.Value.ToString("C", Brazil)}")
        .AppendLine()
        .AppendLine("Dúvidas? É só responder a este e-mail.")
        .ToString();

    public static string SaleSubject(SiteOrder order) => $"Venda no site: {order.Buyer.Company} - {order.Plan}, {order.Value.ToString("C", Brazil)}";

    public static string SaleBody(SiteOrder order) => new StringBuilder()
        .AppendLine(CultureInfo.InvariantCulture, $"O pedido {order.Number} foi pago no site.")
        .AppendLine()
        .AppendLine(CultureInfo.InvariantCulture, $"Empresa: {order.Buyer.Company}")
        .AppendLine(CultureInfo.InvariantCulture, $"CNPJ: {order.Buyer.Cnpj}")
        .AppendLine(CultureInfo.InvariantCulture, $"Quem comprou: {order.Buyer.Name}, {order.Buyer.Email}, {order.Buyer.Phone}")
        .AppendLine(CultureInfo.InvariantCulture, $"Plano: {order.Plan}, até {order.People.ToString("N0", Brazil)} pessoas")
        .AppendLine(CultureInfo.InvariantCulture, $"Valor: {order.Value.ToString("C", Brazil)}")
        .AppendLine()
        .AppendLine("Falta emitir a nota fiscal. O comprador recebe à parte o link para criar o acesso.")
        .ToString();
}
