namespace SipatOnline.Api.Hosting;

/// <summary>
/// Where the traces, metrics and logs go, and under which name. Everything stays off until OTEL_EXPORTER_OTLP_ENDPOINT is
/// set; without it the API behaves exactly as before.
/// </summary>
internal static class OtlpSettings
{
    private const string DefaultServiceName = "sipat-online-api";

    private const string EndpointKey = "OTEL_EXPORTER_OTLP_ENDPOINT";

    /// <summary>
    /// The same id on traces, metrics and logs, so the dashboard shows them as one service (in Docker, the container name).
    /// </summary>
    public static string InstanceId { get; } = Environment.MachineName;

    public static bool IsEnabled(IConfiguration configuration) => !string.IsNullOrWhiteSpace(configuration[EndpointKey]);

    public static string ServiceName(IConfiguration configuration) =>
        configuration["OTEL_SERVICE_NAME"] is { Length: > 0 } name ? name : DefaultServiceName;
}
