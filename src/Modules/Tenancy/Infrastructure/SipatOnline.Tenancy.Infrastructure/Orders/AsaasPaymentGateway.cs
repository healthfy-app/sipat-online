using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using SipatOnline.Tenancy.Application.Orders;

namespace SipatOnline.Tenancy.Infrastructure.Orders;

/// <summary>
/// Asaas (docs.asaas.com, API v3): Pix and boleto on our page, the card on theirs, so no card number ever passes through
/// here. The log keeps the status and Asaas's reason for a refusal, never who was buying.
/// </summary>
public sealed partial class AsaasPaymentGateway(HttpClient http, IOptions<AsaasOptions> options, TimeProvider clock, ILogger<AsaasPaymentGateway> logger)
    : IPaymentGateway
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    public bool IsOn => options.Value.IsOn;

    public bool IsTest => options.Value.IsTest;

    public async Task<PaymentCharge> ChargeAsync(SiteOrder order, CancellationToken cancellationToken)
    {
        var reference = order.Id.ToString("D");
        var customer = await SendAsync<AsaasPayment>(HttpMethod.Post, "customers", new AsaasCustomer(order.Buyer.Company, order.Buyer.Cnpj,
            order.Buyer.Email, order.Buyer.Phone, reference, NotificationDisabled: true), cancellationToken);
        var payment = await SendAsync<AsaasPayment>(HttpMethod.Post, "payments", new AsaasCharge(Required(customer?.Id), BillingType(order.Method),
            order.Value, DueDate(order.Method), $"SIPAT Online: plano {order.Plan}, até {order.People} pessoas. Pedido {order.Number}.", reference), cancellationToken);
        var id = Required(payment?.Id);
        var pix = order.Method == PaymentMethod.Pix
            ? Required((await SendAsync<AsaasPixCode>(HttpMethod.Get, $"payments/{id}/pixQrCode", null, cancellationToken))?.Payload)
            : null;
        return new PaymentCharge(id, payment?.InvoiceUrl, payment?.BankSlipUrl, pix);
    }

    public async Task<GatewayPayment?> FindAsync(string chargeId, CancellationToken cancellationToken)
    {
        var payment = await SendAsync<AsaasPayment>(HttpMethod.Get, $"payments/{Uri.EscapeDataString(chargeId)}", null, cancellationToken);
        if (payment?.Id is null) return null;
        Guid? order = Guid.TryParseExact(payment.ExternalReference, "D", out var id) ? id : null;
        return new GatewayPayment(payment.Id, order, payment.Value, State(payment));
    }

    public Task CancelAsync(string chargeId, CancellationToken cancellationToken) =>
        SendAsync<AsaasPayment>(HttpMethod.Delete, $"payments/{Uri.EscapeDataString(chargeId)}", null, cancellationToken);

    public bool IsAuthentic(string? token) => options.Value.IsOn && token is not null &&
        CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(token), Encoding.UTF8.GetBytes(options.Value.WebhookToken));

    /// <summary>
    /// CONFIRMED is enough for a card (the money only arrives a month later) and for a boleto; a Pix may stay there while a
    /// precautionary hold is looked at, so it only counts once RECEIVED.
    /// </summary>
    private static PaymentState State(AsaasPayment payment) => payment.Status switch
    {
        "RECEIVED" or "RECEIVED_IN_CASH" => PaymentState.Paid,
        "CONFIRMED" when payment.BillingType != "PIX" => PaymentState.Paid,
        "REFUNDED" or "REFUND_REQUESTED" or "REFUND_IN_PROGRESS" => PaymentState.Returned,
        "CHARGEBACK_REQUESTED" or "CHARGEBACK_DISPUTE" or "AWAITING_CHARGEBACK_REVERSAL" => PaymentState.Returned,
        _ => PaymentState.Waiting,
    };

    private static string BillingType(PaymentMethod method) => method switch
    {
        PaymentMethod.Pix => "PIX",
        PaymentMethod.Card => "CREDIT_CARD",
        _ => "BOLETO",
    };

    private string DueDate(PaymentMethod method) => clock.GetUtcNow().ToOffset(options.Value.ClockOffset)
        .AddDays(method == PaymentMethod.Boleto ? options.Value.BoletoDueDays : options.Value.DueDays)
        .ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

    private static string Required(string? value) =>
        string.IsNullOrWhiteSpace(value) ? throw new PaymentGatewayException("Asaas answered without what was asked.") : value;

    private async Task<T?> SendAsync<T>(HttpMethod method, string path, object? body, CancellationToken cancellationToken)
        where T : class
    {
        var resource = path.Split('/')[0];
        try
        {
            using var request = new HttpRequestMessage(method, path);
            if (body is not null) request.Content = JsonContent.Create(body, body.GetType(), options: Json);
            using var response = await http.SendAsync(request, cancellationToken);
            if (method == HttpMethod.Get && response.StatusCode == HttpStatusCode.NotFound) return null;
            if (!response.IsSuccessStatusCode)
            {
                LogRefused(logger, method.Method, resource, (int)response.StatusCode, await response.Content.ReadAsStringAsync(cancellationToken));
                throw new PaymentGatewayException($"Asaas answered {(int)response.StatusCode}.");
            }

            return await response.Content.ReadFromJsonAsync<T>(Json, cancellationToken);
        }
        catch (Exception error) when (error is HttpRequestException or JsonException ||
            (error is OperationCanceledException && !cancellationToken.IsCancellationRequested))
        {
            LogSilent(logger, error, method.Method, resource);
            throw new PaymentGatewayException("Asaas did not answer.", error);
        }
    }

    [LoggerMessage(Level = LogLevel.Error, Message = "O Asaas recusou {Method} {Resource} com {Status}: {Reason}")]
    private static partial void LogRefused(ILogger logger, string method, string resource, int status, string reason);

    [LoggerMessage(Level = LogLevel.Error, Message = "O Asaas não respondeu a {Method} {Resource}.")]
    private static partial void LogSilent(ILogger logger, Exception error, string method, string resource);
}
