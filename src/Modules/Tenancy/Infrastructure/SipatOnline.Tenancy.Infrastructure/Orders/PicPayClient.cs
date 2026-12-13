using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using SipatOnline.Tenancy.Application.Orders;
using SipatOnline.Tenancy.Application.Payments;

namespace SipatOnline.Tenancy.Infrastructure.Orders;

/// <summary>
/// The calls to PicPay (developers-business.picpay.com, Ecommerce Checkout API), signed in as the account. The log keeps the
/// status and PicPay's reason for a refusal, never who was buying nor a credential.
/// </summary>
public sealed partial class PicPayClient(HttpClient http, PicPayTokens tokens, IOptions<PicPayOptions> options, ILogger<PicPayClient> logger)
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web) { DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull };

    /// <summary>Whether PicPay signs this account in, asked of PicPay itself and not of a token already kept.</summary>
    public async Task<bool> AcceptsAsync(PaymentAccount account, CancellationToken cancellationToken) =>
        await AskTokenAsync(account, cancellationToken) is not null;

    internal Task<T?> SendAsync<T>(PaymentAccount account, HttpMethod method, string path, object? body, CancellationToken cancellationToken)
        where T : class =>
        // the documentation does not say how a charge that does not exist is answered: these two mean "not this one", not "not now"
        SendAsync<T>(account, method, path, body,
            status => method == HttpMethod.Get && status is (HttpStatusCode.NotFound or HttpStatusCode.UnprocessableEntity), cancellationToken);

    /// <summary>
    /// A request PicPay may refuse for what it carries, as a card: the refusal, a 4xx, is the answer null. What throws is a
    /// silence, a failure of PicPay's own or a 4xx that says "not now", after which nobody knows whether it was done.
    /// </summary>
    internal Task<T?> TryAsync<T>(PaymentAccount account, string path, object body, CancellationToken cancellationToken)
        where T : class =>
        SendAsync<T>(account, HttpMethod.Post, path, body,
            status => status is >= HttpStatusCode.BadRequest and < HttpStatusCode.InternalServerError and not
                (HttpStatusCode.RequestTimeout or HttpStatusCode.Conflict or HttpStatusCode.TooManyRequests), cancellationToken);

    /// <summary>
    /// Whether the account is signed in, with the sign-in already kept when there is one. For what must not be left in doubt:
    /// asked first, a request of an account PicPay does not take never leaves, and nobody has to wonder what became of it.
    /// </summary>
    internal async Task<bool> IsInAsync(PaymentAccount account, CancellationToken cancellationToken)
    {
        try
        {
            await TokenAsync(account, cancellationToken);
            return true;
        }
        catch (PaymentGatewayException)
        {
            return false;
        }
    }

    private Task<string> TokenAsync(PaymentAccount account, CancellationToken cancellationToken) =>
        tokens.OfAsync(account, async () => await AskTokenAsync(account, cancellationToken) ??
            throw new PaymentGatewayException("PicPay refused the account."), cancellationToken);

    private async Task<T?> SendAsync<T>(PaymentAccount account, HttpMethod method, string path, object? body, Func<HttpStatusCode, bool> isNone,
        CancellationToken cancellationToken)
        where T : class
    {
        var token = await TokenAsync(account, cancellationToken);
        using var request = new HttpRequestMessage(method, new Uri(new Uri(account.IsTest ? options.Value.TestApiUrl : options.Value.ApiUrl), path));
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        if (body is not null) request.Content = JsonContent.Create(body, body.GetType(), options: Json);
        return await AnswerAsync<T>(request, status =>
        {
            if (status == HttpStatusCode.Unauthorized) tokens.Forget(token);
            return isNone(status);
        }, cancellationToken);
    }

    private async Task<PicPayToken?> AskTokenAsync(PaymentAccount account, CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, account.IsTest ? options.Value.TestSignInUrl : options.Value.SignInUrl);
        request.Content = JsonContent.Create(new PicPaySignIn(account.ClientId, account.ClientSecret), options: Json);
        var token = await AnswerAsync<PicPayToken>(request,
            status => status is HttpStatusCode.BadRequest or HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden, cancellationToken);
        return string.IsNullOrWhiteSpace(token?.AccessToken) ? null : token;
    }

    /// <summary>The answer, or null for a refusal that means there is none; anything else that fails is an error.</summary>
    private async Task<T?> AnswerAsync<T>(HttpRequestMessage request, Func<HttpStatusCode, bool> isNone, CancellationToken cancellationToken)
        where T : class
    {
        // "charge/…/refund" and "oauth2/token" say enough; the id of a charge says nothing to who reads the log
        var step = string.Concat(request.RequestUri!.Segments.Select(part => PicPayChargeId.OrderOf(part.TrimEnd('/')) is null ? part : "…/"));
        try
        {
            using var response = await http.SendAsync(request, cancellationToken);
            if (response.IsSuccessStatusCode) return await response.Content.ReadFromJsonAsync<T>(Json, cancellationToken);
            LogRefused(logger, request.Method.Method, step, (int)response.StatusCode, await ReasonAsync(response, cancellationToken));
            return isNone(response.StatusCode) ? null : throw new PaymentGatewayException($"PicPay answered {(int)response.StatusCode}.");
        }
        catch (Exception error) when (error is HttpRequestException or JsonException ||
            (error is OperationCanceledException && !cancellationToken.IsCancellationRequested))
        {
            LogSilent(logger, error, request.Method.Method, step);
            throw new PaymentGatewayException("PicPay did not answer.", error);
        }
    }

    private static async Task<string> ReasonAsync(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        try
        {
            var refusal = await response.Content.ReadFromJsonAsync<PicPayRefusal>(Json, cancellationToken);
            return $"{refusal?.BusinessCode} {Told(refusal?.Message)}".Trim();
        }
        catch (Exception error) when (error is JsonException or NotSupportedException)
        {
            return "sem motivo legível";
        }
    }

    /// <summary>PicPay's own words, without any that may repeat what it was sent: a document, a phone, an e-mail, the token of a card.</summary>
    private static string Told(string? message)
    {
        const int longest = 200;
        var told = string.Join(' ', (message ?? string.Empty).Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)
            .Select(word => word.Any(letter => char.IsDigit(letter) || letter is '@' or '_') ? "…" : word));
        return told.Length > longest ? told[..longest] : told;
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "O PicPay recusou {Method} {Step} com {Status}: {Reason}")]
    private static partial void LogRefused(ILogger logger, string method, string step, int status, string reason);

    [LoggerMessage(Level = LogLevel.Error, Message = "O PicPay não respondeu a {Method} {Step}.")]
    private static partial void LogSilent(ILogger logger, Exception error, string method, string step);
}
