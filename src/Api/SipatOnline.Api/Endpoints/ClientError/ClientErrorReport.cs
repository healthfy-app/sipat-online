namespace SipatOnline.Api.Endpoints.ClientError;

/// <summary>An error of a page, as the browser saw it: where it was, what it says and where in the code it came from.</summary>
public sealed record ClientErrorReport(string? Kind, string? Message, string? Url, string? Source, string? Stack);
