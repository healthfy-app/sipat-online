using System.Globalization;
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
/// The calls to the boletos of PicPay (developers-business.picpay.com, Bank Slip API), signed in as the account that issues
/// them. The log keeps the status and PicPay's reason for a refusal, never who was buying nor a credential.
/// </summary>
public sealed partial class PicPayBoletoClient(HttpClient http, PicPayBoletoTokens tokens, IOptions<PicPayOptions> options,
    ILogger<PicPayBoletoClient> logger)
{
    private const string Slips = "bank-slips";

    /// <summary>How many pages of a list are read: many more than the site fills in the days it asks about.</summary>
    private const int MostPages = 20;

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web) { DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull };

    /// <summary>
    /// Whether PicPay signs this account in, asked of PicPay itself and not of a token already kept. The token it gives is the
    /// one in use from here on: the documentation does not say whether the one before it stays good.
    /// </summary>
    public async Task<bool> AcceptsAsync(BoletoAccount account, CancellationToken cancellationToken)
    {
        if (await AskTokenAsync(account, cancellationToken) is not { } token) return false;
        tokens.Keep(account, token);
        return true;
    }

    internal async Task<PicPayBoleto> IssueAsync(BoletoAccount account, PicPayBoletoIssue issue, CancellationToken cancellationToken) =>
        (await SendAsync(account, HttpMethod.Post, Slips, issue, ReadAsync<PicPayBoletoFound>, (_, _) => false, cancellationToken))?.Data ??
        throw new PaymentGatewayException("PicPay answered without the boleto.");

    /// <summary>The boleto by the id PicPay gave it, or null when there is none.</summary>
    internal async Task<PicPayBoleto?> FindAsync(BoletoAccount account, Guid boleto, CancellationToken cancellationToken) =>
        (await SendAsync(account, HttpMethod.Get, $"{Slips}/{boleto:D}", null, ReadAsync<PicPayBoletoFound>,
            (status, _) => status == HttpStatusCode.NotFound, cancellationToken))?.Data;

    /// <summary>
    /// The boletos a search finds. The documentation shows that the list comes in pages and not how to ask for the next one;
    /// "page" is the usual name, and a page that brings nothing new, as when the name is ignored, ends the reading.
    /// </summary>
    internal async Task<IReadOnlyList<PicPayBoleto>> ListAsync(BoletoAccount account, string search, CancellationToken cancellationToken)
    {
        var found = new Dictionary<Guid, PicPayBoleto>();
        for (var page = 1; page <= MostPages; page++)
        {
            var turn = page == 1 ? string.Empty : string.Create(CultureInfo.InvariantCulture, $"&page={page}");
            var answer = await SendAsync(account, HttpMethod.Get, $"{Slips}?{search}{turn}", null, ReadAsync<PicPayBoletoPage>, (_, _) => false, cancellationToken);
            var before = found.Count;
            foreach (var boleto in answer?.Data ?? []) found[boleto.CorrelationId] = boleto;
            if (found.Count == before || answer?.Pages is not { } pages || pages.TotalPages <= page) break;
        }

        return [.. found.Values];
    }

    /// <summary>Asks for the boleto to be taken back. PicPay takes the request and tells the banks in its own time.</summary>
    internal Task CancelAsync(BoletoAccount account, Guid boleto, CancellationToken cancellationToken) =>
        SendAsync<object>(account, HttpMethod.Delete, $"{Slips}/{boleto:D}/cancel", null, (_, _) => Task.FromResult<object?>(null),
            (_, refusal) => refusal is { IsAlreadyLeaving: true }, cancellationToken);

    /// <summary>The boleto as a PDF, or null when PicPay does not have it, or not yet.</summary>
    internal Task<byte[]?> FileAsync(BoletoAccount account, Guid boleto, CancellationToken cancellationToken) =>
        SendAsync(account, HttpMethod.Get, $"{Slips}/{boleto:D}/download-file", null, ReadFileAsync,
            (status, _) => status is HttpStatusCode.BadRequest or HttpStatusCode.NotFound, cancellationToken);

    /// <summary>A call signed in as the account. A token refused before its time had nothing done with it: the call goes once more, with another.</summary>
    private async Task<T?> SendAsync<T>(BoletoAccount account, HttpMethod method, string path, object? body,
        Func<HttpContent, CancellationToken, Task<T?>> read, Func<HttpStatusCode, PicPayBoletoRefusal?, bool> isNone, CancellationToken cancellationToken)
        where T : class
    {
        for (var isAgain = false; ; isAgain = true)
        {
            var token = await tokens.OfAsync(account, async () => await AskTokenAsync(account, cancellationToken) ??
                throw new PaymentGatewayException("PicPay refused the account of the boletos."), cancellationToken);
            using var request = new HttpRequestMessage(method, new Uri(new Uri(options.Value.BoletoApiUrl), path));
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
            if (body is not null) request.Content = JsonContent.Create(body, body.GetType(), options: Json);
            var isStale = false;
            var answer = await AnswerAsync(request, read, (status, refusal) =>
            {
                if (status == HttpStatusCode.Unauthorized) tokens.Forget(token);
                isStale = status == HttpStatusCode.Unauthorized && !isAgain;
                return isStale || isNone(status, refusal);
            }, cancellationToken);
            if (!isStale) return answer;
        }
    }

    private async Task<PicPayToken?> AskTokenAsync(BoletoAccount account, CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, options.Value.BoletoSignInUrl);
        request.Content = JsonContent.Create(new PicPaySignIn(account.ClientId, account.ClientSecret), options: Json);
        var token = await AnswerAsync(request, ReadAsync<PicPayToken>,
            (status, _) => status is HttpStatusCode.BadRequest or HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden, cancellationToken);
        return string.IsNullOrWhiteSpace(token?.AccessToken) ? null : token;
    }

    /// <summary>The answer, or null for a refusal that means there is none; anything else that fails is an error.</summary>
    private async Task<T?> AnswerAsync<T>(HttpRequestMessage request, Func<HttpContent, CancellationToken, Task<T?>> read,
        Func<HttpStatusCode, PicPayBoletoRefusal?, bool> isNone, CancellationToken cancellationToken)
        where T : class
    {
        // "bank-slips/…/cancel" says enough; the id of a boleto says nothing to who reads the log
        var step = string.Concat(request.RequestUri!.Segments.Select(part => Guid.TryParse(part.TrimEnd('/'), out _) ? "…/" : part));
        try
        {
            using var response = await http.SendAsync(request, cancellationToken);
            if (response.IsSuccessStatusCode) return await read(response.Content, cancellationToken);
            var refusal = await RefusalAsync(response, cancellationToken);
            LogRefused(logger, request.Method.Method, step, (int)response.StatusCode, $"{refusal?.Type} {PicPayWords.Told(refusal?.Detail)}".Trim());
            return isNone(response.StatusCode, refusal) ? null : throw new PaymentGatewayException($"PicPay answered {(int)response.StatusCode}.");
        }
        catch (Exception error) when (error is HttpRequestException or JsonException ||
            (error is OperationCanceledException && !cancellationToken.IsCancellationRequested))
        {
            LogSilent(logger, error, request.Method.Method, step);
            throw new PaymentGatewayException("PicPay did not answer.", error);
        }
    }

    private static Task<T?> ReadAsync<T>(HttpContent content, CancellationToken cancellationToken)
        where T : class =>
        content.ReadFromJsonAsync<T>(Json, cancellationToken);

    private static async Task<byte[]?> ReadFileAsync(HttpContent content, CancellationToken cancellationToken) =>
        await content.ReadAsByteArrayAsync(cancellationToken) is { } file && file.AsSpan().StartsWith("%PDF"u8) ? file : null;

    private static async Task<PicPayBoletoRefusal?> RefusalAsync(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        try
        {
            return await response.Content.ReadFromJsonAsync<PicPayBoletoRefusal>(Json, cancellationToken);
        }
        catch (Exception error) when (error is JsonException or NotSupportedException)
        {
            return null;
        }
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "O PicPay recusou {Method} {Step} dos boletos com {Status}: {Reason}")]
    private static partial void LogRefused(ILogger logger, string method, string step, int status, string reason);

    [LoggerMessage(Level = LogLevel.Error, Message = "O PicPay não respondeu a {Method} {Step} dos boletos.")]
    private static partial void LogSilent(ILogger logger, Exception error, string method, string step);
}
