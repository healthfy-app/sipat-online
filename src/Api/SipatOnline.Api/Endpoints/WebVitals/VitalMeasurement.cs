namespace SipatOnline.Api.Endpoints.WebVitals;

/// <summary>One of the page's measures, by the name Google gives it (LCP, INP, CLS…).</summary>
public sealed record VitalMeasurement(string? Name, double Value);
