using System.Text.Json.Serialization;

namespace SipatOnline.Api.Endpoints.ClientError;

/// <summary>One thing the content policy leaves out: the rule, the address asked for, and where it was asked.</summary>
public sealed record CspViolation(
    [property: JsonPropertyName("effective-directive")] string? Directive,
    [property: JsonPropertyName("violated-directive")] string? Violated,
    [property: JsonPropertyName("blocked-uri")] string? Blocked,
    [property: JsonPropertyName("document-uri")] string? Document,
    [property: JsonPropertyName("source-file")] string? Source);
