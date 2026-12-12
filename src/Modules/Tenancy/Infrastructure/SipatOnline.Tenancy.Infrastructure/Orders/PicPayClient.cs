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

    internal async Task<T?> SendAsync<T>(PaymentAccount account, HttpMethod method, string path, object? body, CancellationToken cancellationToken)
        where T : class
    {
        var token = await tokens.OfAsync(account, async () => await AskTokenAsync(account, cancellationToken) ??
            throw new PaymentGatewayException("PicPay refused the account."), cancellationToken);
        using var request = new HttpRequestMessage(method, new Uri(new Uri(account.IsTest ? options.Value.TestApiUrl : options.Value.ApiUrl), path));
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        if (body is not null) request.Content = JsonContent.Create(body, body.GetType(), options: Json);
        return await AnswerAsync<T>(request, status =>
        {
            if (status == HttpStatusCode.Unauthorized) tokens.Forget(token);
            // the documentation does not say how a charge that does not exist is answered: these two mean "not this one", not "not now"
            return method == HttpMethod.Get && status is (HttpStatusCode.NotFound or HttpStatusCode.UnprocessableEntity);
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
            return $"{refusal?.BusinessCode} {refusal?.Message}".Trim();
        }
        catch (Exception error) when (error is JsonException or NotSupportedException)
        {
            return "sem motivo legível";
        }
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "O PicPay recusou {Method} {Step} com {Status}: {Reason}")]
    private static partial void LogRefused(ILogger logger, string method, string step, int status, string reason);

    [LoggerMessage(Level = LogLevel.Error, Message = "O PicPay não respondeu a {Method} {Step}.")]
    private static partial void LogSilent(ILogger logger, Exception error, string method, string step);
}
