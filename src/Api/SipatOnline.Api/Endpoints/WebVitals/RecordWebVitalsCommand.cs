namespace SipatOnline.Api.Endpoints.WebVitals;

/// <summary>A browser's measures and the address they came from, which says of whom the page is.</summary>
public sealed record RecordWebVitalsCommand(VitalsReport Report, string Host);
