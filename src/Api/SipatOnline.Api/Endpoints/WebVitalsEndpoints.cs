using System.Diagnostics;
using System.Diagnostics.Metrics;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using SipatOnline.Infrastructure;

namespace SipatOnline.Api.Endpoints;

/// <summary>
/// How fast the pages are on the people's own devices: the browser measures the Core Web Vitals (Google's web-vitals
/// library) and sends them here when the page is hidden or left. They become histograms of the observability
/// dashboard, by page, company and kind of device; nothing is written to the database and nothing names the person.
/// Like the error reports, it needs no session and no CSRF token: a per-address limit and a tiny body keep it honest.
/// </summary>
public static partial class WebVitalsEndpoints
{
    public const string MeterName = "SipatOnline.Web";
    public const string RateLimitPolicy = "client-vitals";

    private static readonly Meter Meter = new(MeterName);

    private static readonly double[] TimeBuckets = [100, 250, 500, 800, 1000, 1500, 1800, 2000, 2500, 3000, 4000, 5000, 7000, 10000, 15000, 20000, 30000];
    private static readonly double[] InteractionBuckets = [16, 50, 100, 150, 200, 300, 400, 500, 750, 1000, 1500, 2000, 3000];
    private static readonly double[] ShiftBuckets = [0.01, 0.025, 0.05, 0.1, 0.15, 0.25, 0.5, 1, 2];

    private static readonly Dictionary<string, (Histogram<double> Histogram, double Max)> Metrics = new(StringComparer.Ordinal)
    {
        ["LCP"] = (Time("sipat.web.lcp", "Maior elemento pintado (Largest Contentful Paint)"), 120_000),
        ["FCP"] = (Time("sipat.web.fcp", "Primeira pintura (First Contentful Paint)"), 120_000),
        ["TTFB"] = (Time("sipat.web.ttfb", "Primeiro byte da página (Time to First Byte)"), 120_000),
        ["INP"] = (Meter.CreateHistogram("sipat.web.inp", "ms", "Resposta ao toque ou clique (Interaction to Next Paint)",
            advice: new InstrumentAdvice<double> { HistogramBucketBoundaries = InteractionBuckets }), 60_000),
        ["CLS"] = (Meter.CreateHistogram<double>("sipat.web.cls", null, "Quanto a página pula enquanto carrega (Cumulative Layout Shift)",
            advice: new InstrumentAdvice<double> { HistogramBucketBoundaries = ShiftBuckets }), 50),
    };

    private static readonly HashSet<string> Devices = new(StringComparer.Ordinal) { "phone", "tablet", "desktop" };
    private static readonly HashSet<string> Connections = new(StringComparer.Ordinal) { "slow-2g", "2g", "3g", "4g" };

    public static IEndpointRouteBuilder MapWebVitalsEndpoints(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapPost("/api/client-vitals", (VitalsReport report, HttpContext context, IOptions<TenantRuntimeOptions> tenantOptions) =>
            {
                if (report.Metrics is not { Count: > 0 and <= 10 })
                {
                    return Results.NoContent();
                }

                var tags = new TagList
                {
                    { "page", PageShape(report.Page) },
                    { "company", Company(context.Request.Host.Host, tenantOptions.Value) },
                    { "device", report.Device is { } device && Devices.Contains(device) ? device : "unknown" },
                    { "connection", report.Connection is { } connection && Connections.Contains(connection) ? connection : "unknown" },
                };
                foreach (var metric in report.Metrics)
                {
                    if (metric.Name is { } name && Metrics.TryGetValue(name, out var target) &&
                        double.IsFinite(metric.Value) && metric.Value >= 0 && metric.Value <= target.Max)
                    {
                        target.Histogram.Record(metric.Value, tags);
                    }
                }

                return Results.NoContent();
            })
            .AllowAnonymous()
            .RequireRateLimiting(RateLimitPolicy)
            .WithMetadata(new RequestSizeLimitAttribute(4_096))
            .WithTags("Observability");
        return endpoints;
    }

    private static Histogram<double> Time(string name, string description) =>
        Meter.CreateHistogram(name, "ms", description, advice: new InstrumentAdvice<double> { HistogramBucketBoundaries = TimeBuckets });

    /// <summary>
    /// The page as the browser shaped it (see vitals.ts), checked again here: up to four parts of lower-case letters,
    /// digits and hyphens, or {id}. Anything else is "other", so a made-up address cannot fill the dashboard.
    /// </summary>
    public static string PageShape(string? page)
    {
        if (string.IsNullOrEmpty(page) || page.Length > 120)
        {
            return "other";
        }

        return page == "/" || PagePattern().IsMatch(page) ? page : "other";
    }

    // the request only reaches here on an address the tenant middleware accepted: the operation's or a real company's
    private static string Company(string host, TenantRuntimeOptions options)
    {
        if (options.IsPlatformHost(host))
        {
            return "operacao";
        }

        var baseDomain = options.BaseDomain.Trim().TrimEnd('.').ToLowerInvariant();
        host = host.TrimEnd('.').ToLowerInvariant();
        return host.EndsWith($".{baseDomain}", StringComparison.Ordinal) ? host[..^(baseDomain.Length + 1)] : "dominio-proprio";
    }

    [GeneratedRegex(@"^(/([a-z0-9-]{1,40}|\{id\})){1,4}$")]
    private static partial Regex PagePattern();
}

public sealed record VitalsReport(string? Page, string? Device, string? Connection, IReadOnlyList<VitalMeasurement>? Metrics);

public sealed record VitalMeasurement(string? Name, double Value);
