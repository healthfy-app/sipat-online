using Npgsql;
using OpenTelemetry;
using OpenTelemetry.Metrics;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;
using SipatOnline.Api.Endpoints.WebVitals;
using SipatOnline.Api.Hosting.Health;
using SipatOnline.Learning.Endpoints.Shared;

namespace SipatOnline.Api.Hosting;

/// <summary>Traces and metrics over OpenTelemetry (OTLP), when there is somewhere to send them (<see cref="OtlpSettings"/>).</summary>
internal static class Observability
{
    public static WebApplicationBuilder AddSipatObservability(this WebApplicationBuilder builder)
    {
        if (!OtlpSettings.IsEnabled(builder.Configuration))
        {
            return builder;
        }

        builder.Services.AddOpenTelemetry()
            .ConfigureResource(resource => resource
                .AddService(
                    OtlpSettings.ServiceName(builder.Configuration),
                    serviceVersion: typeof(Observability).Assembly.GetName().Version?.ToString(),
                    autoGenerateServiceInstanceId: false,
                    serviceInstanceId: OtlpSettings.InstanceId)
                .AddAttributes([new("deployment.environment.name", builder.Environment.EnvironmentName)]))
            .WithTracing(tracing => tracing
                .SetSampler(new SkipBackgroundDatabaseSampler())
                .AddAspNetCoreInstrumentation(options =>
                {
                    // the health probe runs every 30 s and would bury the real requests
                    options.Filter = context => !HealthEndpoints.IsHealth(context.Request.Path);
                })
                // every outgoing HTTP call, including the R2 (S3) calls of the AWS SDK;
                // query-string values are redacted by the instrumentation itself
                .AddHttpClientInstrumentation()
                // the SQL that EF Core sends through Npgsql (text with $1 placeholders, never the values)
                .AddNpgsql())
            .WithMetrics(metrics => metrics
                .AddAspNetCoreInstrumentation()
                .AddHttpClientInstrumentation()
                .AddRuntimeInstrumentation()
                .AddNpgsqlInstrumentation()
                // how many videos (and bytes) the API passed on itself, for the networks that do not reach the storage
                .AddMeter(VideoRelay.MeterName)
                // how fast the pages are on the people's own devices (Core Web Vitals sent by the browser)
                .AddMeter(WebVitalsMeter.Name))
            // reads OTEL_EXPORTER_OTLP_ENDPOINT, _PROTOCOL and _HEADERS (environment or configuration)
            .UseOtlpExporter();

        return builder;
    }
}
