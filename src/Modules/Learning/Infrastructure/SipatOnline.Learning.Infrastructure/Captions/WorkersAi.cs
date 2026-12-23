using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using SipatOnline.Learning.Application;

namespace SipatOnline.Learning.Infrastructure.Captions;

/// <summary>One request to a model on Cloudflare Workers AI, with the account and the token of the subtitles.</summary>
internal static class WorkersAi
{
    /// <summary>The answer of the model. Anything but a success throws (see <see cref="Refused"/>).</summary>
    public static async Task<HttpResponseMessage> RunAsync(
        this HttpClient http, VideoCaptionOptions options, TimeProvider clock, string model, object input, CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, $"{options.AccountsUrl}/{Uri.EscapeDataString(options.AccountId)}/ai/run/{model}")
        {
            Content = JsonContent.Create(input)
        };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", options.ApiToken);
        var response = await SendAsync(http, request, cancellationToken);
        if (response.IsSuccessStatusCode) return response;

        using (response)
        {
            var body = await response.Content.ReadAsStringAsync(cancellationToken);
            throw Refused(response.StatusCode, body, clock.GetUtcNow(), options.BurstWait);
        }
    }

    private static async Task<HttpResponseMessage> SendAsync(HttpClient http, HttpRequestMessage request, CancellationToken cancellationToken)
    {
        try
        {
            return await http.SendAsync(request, cancellationToken);
        }
        catch (TaskCanceledException exception) when (!cancellationToken.IsCancellationRequested)
        {
            throw new WorkFailedException("O Workers AI demorou demais para responder.", exception);
        }
        catch (HttpRequestException exception)
        {
            throw new WorkFailedException("Não foi possível falar com o Workers AI.", exception);
        }
    }

    /// <summary>
    /// What a refusal means: "not now" (429) until the next 00:00 UTC, when the free allocation of the day starts over
    /// (code 4006), or for <paramref name="burstWait"/> when too many requests came at once; anything else is a failure.
    /// </summary>
    private static Exception Refused(HttpStatusCode status, string body, DateTimeOffset now, TimeSpan burstWait)
    {
        var message = $"Workers AI respondeu {(int)status}: {body[..Math.Min(body.Length, 300)]}";
        if (status != HttpStatusCode.TooManyRequests)
        {
            // what it answered goes to the log with the cause; the panel says what it means
            var meaning = status is HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden
                ? "A chave do Workers AI foi recusada (token sem permissão ou expirado)."
                : $"O Workers AI recusou o pedido (código {(int)status}).";
            return new WorkFailedException(meaning, new HttpRequestException(message, null, status));
        }

        var daily = body.Contains("4006", StringComparison.Ordinal) || body.Contains("daily free allocation", StringComparison.OrdinalIgnoreCase);
        var resumeAt = daily ? new DateTimeOffset(now.UtcDateTime.Date.AddDays(1).AddMinutes(1), TimeSpan.Zero) : now + burstWait;
        return new EngineBusyException(message, resumeAt, daily);
    }
}
