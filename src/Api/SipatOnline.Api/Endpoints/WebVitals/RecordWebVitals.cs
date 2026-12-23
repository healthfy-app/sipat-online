using System.Diagnostics;
using Microsoft.Extensions.Options;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Infrastructure.Configuration;

namespace SipatOnline.Api.Endpoints.WebVitals;

/// <summary>
/// The page's measures become histograms of the observability dashboard, by page, company and kind of device; nothing is
/// written to the database and nothing names the person. What is not a measure we know is left out, without a word.
/// </summary>
public sealed class RecordWebVitals(WebVitalsMeter meter, IOptions<TenantRuntimeOptions> tenants) : IUseCase<RecordWebVitalsCommand, Done>
{
    private const int MostMeasures = 10;
    private const string Unknown = "unknown";

    private static readonly HashSet<string> Devices = new(StringComparer.Ordinal) { "phone", "tablet", "desktop" };
    private static readonly HashSet<string> Connections = new(StringComparer.Ordinal) { "slow-2g", "2g", "3g", "4g" };

    public Task<Result<Done>> HandleAsync(RecordWebVitalsCommand command, CancellationToken cancellationToken)
    {
        var report = command.Report;
        if (report.Metrics is not { Count: > 0 and <= MostMeasures } measures) return Task.FromResult(Done.Success);

        var tags = new TagList
        {
            { "page", PageShape.Of(report.Page) },
            { "company", CompanyOf(command.Host) },
            { "device", report.Device is { } device && Devices.Contains(device) ? device : Unknown },
            { "connection", report.Connection is { } connection && Connections.Contains(connection) ? connection : Unknown },
        };
        foreach (var measure in measures) meter.Record(measure, tags);
        return Task.FromResult(Done.Success);
    }

    // the request only reaches here on an address the tenant middleware accepted: the operation's or a real company's
    private string CompanyOf(string host) =>
        tenants.Value.IsPlatformHost(host) ? "operacao" : tenants.Value.SubdomainOf(host) ?? "dominio-proprio";
}
