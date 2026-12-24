using System.Diagnostics;
using System.Diagnostics.Metrics;

namespace SipatOnline.Api.Endpoints.WebVitals;

/// <summary>The histograms of the pages' speed, one for each Core Web Vital, and the largest value each believes.</summary>
public sealed class WebVitalsMeter : IDisposable
{
    public const string Name = "SipatOnline.Web";

    private const double LongestLoad = 120_000;
    private const double LongestInteraction = 60_000;
    private const double LargestShift = 50;

    private static readonly double[] LoadBuckets = [100, 250, 500, 800, 1000, 1500, 1800, 2000, 2500, 3000, 4000, 5000, 7000, 10000, 15000, 20000, 30000];
    private static readonly double[] InteractionBuckets = [16, 50, 100, 150, 200, 300, 400, 500, 750, 1000, 1500, 2000, 3000];
    private static readonly double[] ShiftBuckets = [0.01, 0.025, 0.05, 0.1, 0.15, 0.25, 0.5, 1, 2];

    private readonly Meter meter = new(Name);
    private readonly Dictionary<string, (Histogram<double> Histogram, double Largest)> vitals;

    public WebVitalsMeter() => vitals = new(StringComparer.Ordinal)
    {
        ["LCP"] = (Histogram("sipat.web.lcp", "ms", WebVitalsWords.LargestPaint, LoadBuckets), LongestLoad),
        ["FCP"] = (Histogram("sipat.web.fcp", "ms", WebVitalsWords.FirstPaint, LoadBuckets), LongestLoad),
        ["TTFB"] = (Histogram("sipat.web.ttfb", "ms", WebVitalsWords.FirstByte, LoadBuckets), LongestLoad),
        ["INP"] = (Histogram("sipat.web.inp", "ms", WebVitalsWords.Interaction, InteractionBuckets), LongestInteraction),
        ["CLS"] = (Histogram("sipat.web.cls", null, WebVitalsWords.LayoutShift, ShiftBuckets), LargestShift),
    };

    /// <summary>Counts a measure, unless it is not one of these or its value makes no sense.</summary>
    public void Record(VitalMeasurement measure, in TagList tags)
    {
        if (measure.Name is { } name && vitals.TryGetValue(name, out var vital) &&
            double.IsFinite(measure.Value) && measure.Value >= 0 && measure.Value <= vital.Largest)
        {
            vital.Histogram.Record(measure.Value, tags);
        }
    }

    public void Dispose() => meter.Dispose();

    private Histogram<double> Histogram(string name, string? unit, string description, double[] buckets) =>
        meter.CreateHistogram(name, unit, description, advice: new InstrumentAdvice<double> { HistogramBucketBoundaries = buckets });
}
