namespace SipatOnline.Api.Endpoints.WebVitals;

/// <summary>What a browser measured of one page, and on what kind of device and connection.</summary>
public sealed record VitalsReport(string? Page, string? Device, string? Connection, IReadOnlyList<VitalMeasurement>? Metrics);
