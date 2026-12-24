using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using SipatOnline.Tenancy.Application.Orders.Charging;
using SipatOnline.Tenancy.Domain.Payments;

namespace SipatOnline.Tenancy.Infrastructure.Orders;

/// <summary>
/// The calls to Asaas (docs.asaas.com, API v3), with the key of the account. The log keeps the status and Asaas's reason for a
/// refusal, never who was buying nor the key.
/// </summary>
public sealed partial class AsaasClient(HttpClient http, IOptions<AsaasOptions> options, ILogger<AsaasClient> logger)
{
    private const string KeyHeader = "access_token";

    /// <summary>Who keeps the files of Asaas: a boleto is fetched from nowhere else.</summary>
    private const string FilesDomain = "asaas.com";

    /// <summary>A word of a refusal with this many digits may be a document or a phone.</summary>
    private const int TellingDigits = 6;

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web) { DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull };

    /// <summary>Whether Asaas takes this key to see the charges. Nothing is made.</summary>
    public async Task<bool> AcceptsAsync(PaymentAccount account, CancellationToken cancellationToken) =>
        await SendAsync<AsaasPage<AsaasPayment>>(account, HttpMethod.Get, "payments?limit=1", null,
            status => status is HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden, cancellationToken) is not null;

    /// <summary>The answer, or null for something asked about that is not there; a silence or any other refusal throws.</summary>
    internal Task<T?> SendAsync<T>(PaymentAccount account, HttpMethod method, string path, object? body, CancellationToken cancellationToken)
        where T : class =>
        SendAsync<T>(account, method, path, body, status => method == HttpMethod.Get && status == HttpStatusCode.NotFound, cancellationToken);

    /// <summary>A file of Asaas, as the PDF of a boleto, which its address alone opens: the key does not go along.</summary>
    internal async Task<byte[]?> FileAsync(string? address, CancellationToken cancellationToken)
    {
        if (!Uri.TryCreate(address, UriKind.Absolute, out var url) || url.Scheme != Uri.UriSchemeHttps ||
            (url.Host != FilesDomain && !url.Host.EndsWith($".{FilesDomain}", StringComparison.OrdinalIgnoreCase)))
        {
            return null;
        }

        return await AnswerAsync<byte[]>(new HttpRequestMessage(HttpMethod.Get, url), "boleto", _ => false,
            async response => await response.Content.ReadAsByteArrayAsync(cancellationToken), cancellationToken);
    }

    private Task<T?> SendAsync<T>(PaymentAccount account, HttpMethod method, string path, object? body, Func<HttpStatusCode, bool> isNone,
        CancellationToken cancellationToken)
        where T : class
    {
        var request = new HttpRequestMessage(method, new Uri(new Uri(account.IsTest ? options.Value.TestApiUrl : options.Value.ApiUrl), path));
        request.Headers.TryAddWithoutValidation(KeyHeader, account.ApiKey);
        if (body is not null) request.Content = JsonContent.Create(body, body.GetType(), options: Json);
        // "payments" and "customers" say enough: what comes after may be an id or a search
        return AnswerAsync(request, path.Split('/', '?')[0], isNone, response => response.Content.ReadFromJsonAsync<T>(Json, cancellationToken), cancellationToken);
    }

    /// <summary>What was asked for, read by the caller; null for a refusal that means there is none. The request ends here.</summary>
    private async Task<T?> AnswerAsync<T>(HttpRequestMessage request, string step, Func<HttpStatusCode, bool> isNone,
        Func<HttpResponseMessage, Task<T?>> read, CancellationToken cancellationToken)
        where T : class
    {
        using (request)
        {
            try
            {
                using var response = await http.SendAsync(request, cancellationToken);
                if (response.IsSuccessStatusCode) return await read(response);
                LogRefused(logger, request.Method.Method, step, (int)response.StatusCode, await ReasonAsync(response, cancellationToken));
                return isNone(response.StatusCode) ? null : throw new PaymentGatewayException($"Asaas answered {(int)response.StatusCode}.");
            }
            catch (Exception error) when (error is HttpRequestException or JsonException ||
                (error is OperationCanceledException && !cancellationToken.IsCancellationRequested))
            {
                LogSilent(logger, error, request.Method.Method, step);
                throw new PaymentGatewayException("Asaas did not answer.", error);
            }
        }
    }

    private static async Task<string> ReasonAsync(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        try
        {
            var refusal = await response.Content.ReadFromJsonAsync<AsaasRefusal>(Json, cancellationToken);
            return string.Join("; ", refusal?.Errors?.Select(reason => $"{reason.Code} {Told(reason.Description)}".Trim()) ?? []);
        }
        catch (Exception error) when (error is JsonException or NotSupportedException)
        {
            return AsaasWords.NoReason;
        }
    }

    /// <summary>The sentence of Asaas without what may be a document, a phone or an e-mail in it.</summary>
    private static string Told(string? sentence) => string.Join(' ', (sentence ?? string.Empty).Split(' ', StringSplitOptions.RemoveEmptyEntries)
        .Where(word => !word.Contains('@', StringComparison.Ordinal) && word.Count(char.IsAsciiDigit) < TellingDigits));

    [LoggerMessage(Level = LogLevel.Warning, Message = "O Asaas recusou {Method} {Step} com {Status}: {Reason}")]
    private static partial void LogRefused(ILogger logger, string method, string step, int status, string reason);

    [LoggerMessage(Level = LogLevel.Error, Message = "O Asaas não respondeu a {Method} {Step}.")]
    private static partial void LogSilent(ILogger logger, Exception error, string method, string step);
}
