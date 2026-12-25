using System.Text.Json.Serialization;

namespace SipatOnline.Api.Endpoints.ClientError;

/// <summary>What the browser posts on its own (<c>report-uri</c>) when a page asks for something the content policy leaves out.</summary>
public sealed record CspReport([property: JsonPropertyName("csp-report")] CspViolation? Violation);
