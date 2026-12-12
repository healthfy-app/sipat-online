using System.Net;

namespace SipatOnline.Learning.Infrastructure.Captions;

public static class WorkersAiError
{
    public static readonly TimeSpan BurstWait = TimeSpan.FromMinutes(5);

    /// <summary>The exception for a Workers AI answer that was not a success.</summary>
    public static HttpRequestException From(HttpStatusCode status, string body, DateTimeOffset now)
    {
        var message = $"Workers AI respondeu {(int)status}: {body[..Math.Min(body.Length, 300)]}";
        if (status != HttpStatusCode.TooManyRequests)
        {
            return new HttpRequestException(message, null, status);
        }

        var daily = body.Contains("4006", StringComparison.Ordinal) || body.Contains("daily free allocation", StringComparison.OrdinalIgnoreCase);
        var resumeAt = daily ? new DateTimeOffset(now.UtcDateTime.Date.AddDays(1).AddMinutes(1), TimeSpan.Zero) : now + BurstWait;
        return new WorkersAiLimitException(message, resumeAt, daily);
    }
}
