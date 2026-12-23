using Serilog;
using Serilog.Events;

namespace SipatOnline.Api.Hosting;

/// <summary>The API's log: the console always; OTLP as well when there is somewhere to send it (<see cref="OtlpSettings"/>).</summary>
internal static class LoggingServices
{
    /// <summary>The frameworks that write a line for every step of a request, a command or a call.</summary>
    private static readonly string[] Frameworks = ["Microsoft.EntityFrameworkCore", "Microsoft.AspNetCore", "System.Net.Http.HttpClient"];

    /// <summary>Of those, the ones whose steps the trace already shows.</summary>
    private static readonly string[] Traced = ["Microsoft.EntityFrameworkCore", "Microsoft.AspNetCore"];

    public static WebApplicationBuilder AddSipatLogging(this WebApplicationBuilder builder)
    {
        builder.Host.UseSerilog((context, logger) =>
        {
            logger
                .MinimumLevel.Information()
                .Enrich.FromLogContext()
                .WriteTo.Console();
            if (OtlpSettings.IsEnabled(context.Configuration))
            {
                WriteToOtlp(logger, context.Configuration, context.HostingEnvironment.EnvironmentName);
            }

            if (context.HostingEnvironment.IsDevelopment()) return;
            // Outside Development only warnings and errors of the frameworks: every SQL command, every endpoint step
            // and every R2 call at Information would write several lines per request (a save every 10 s per viewer).
            // The one line per request of the request logging stays.
            foreach (var framework in Frameworks) logger.MinimumLevel.Override(framework, LogEventLevel.Warning);
        });
        return builder;
    }

    private static void WriteToOtlp(LoggerConfiguration logger, IConfiguration configuration, string environmentName) =>
        // The routine Information lines of EF Core and ASP.NET Core (each SQL command, each
        // endpoint step) stay on the console only: the trace already shows them, and they would
        // multiply the volume sent. Their warnings and errors, and the one line per request of
        // the request logging, still go. The sink reads the same OTEL_EXPORTER_OTLP_* variables;
        // configuration first so that appsettings or user secrets work too.
        logger.WriteTo.Logger(otlp => otlp
            .Filter.ByExcluding(IsRoutineFrameworkEvent)
            .WriteTo.OpenTelemetry(
                options =>
                {
                    options.ResourceAttributes["service.name"] = OtlpSettings.ServiceName(configuration);
                    options.ResourceAttributes["service.instance.id"] = OtlpSettings.InstanceId;
                    options.ResourceAttributes["deployment.environment.name"] = environmentName;
                },
                key => configuration[key] ?? Environment.GetEnvironmentVariable(key)));

    private static bool IsRoutineFrameworkEvent(LogEvent logEvent) =>
        logEvent.Level <= LogEventLevel.Information &&
        logEvent.Properties.TryGetValue("SourceContext", out var source) &&
        source is ScalarValue { Value: string name } &&
        Traced.Any(framework => name.StartsWith(framework, StringComparison.Ordinal));
}
