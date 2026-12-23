using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Api.Endpoints.ClientError;

/// <summary>One line in the log for an error of someone's browser, each part of it cut to size. Nothing else is kept of it.</summary>
public sealed class ReportClientError(ILoggerFactory loggers) : IUseCase<ClientErrorReport, Done>
{
    /// <summary>The name the browsers' lines have in the log, apart from the API's own.</summary>
    private const string Category = "SipatOnline.Web";

    private const int LongestText = 2_000;
    private const int LongestAddress = 300;
    private const int LongestKind = 40;

    private readonly ILogger logger = loggers.CreateLogger(Category);

    public Task<Result<Done>> HandleAsync(ClientErrorReport report, CancellationToken cancellationToken)
    {
        // source and stack go as searchable properties, not in the message text
        using (logger.BeginScope(new Dictionary<string, object?>
        {
            ["ClientSource"] = Clip(report.Source, LongestAddress),
            ["ClientStack"] = Clip(report.Stack, LongestText)
        }))
        {
            logger.LogWarning(
                "Erro no navegador ({Kind}): {ClientMessage} em {ClientPath}",
                Clip(report.Kind, LongestKind) ?? "error",
                Clip(report.Message, LongestText) ?? "(sem mensagem)",
                PathOnly(report.Url) ?? "?");
        }

        return Task.FromResult(Done.Success);
    }

    private static string? Clip(string? value, int length) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Length <= length ? value : value[..length];

    // the query string may carry ids or tokens; only the path is kept
    private static string? PathOnly(string? url)
    {
        if (string.IsNullOrWhiteSpace(url)) return null;
        return Clip(Uri.TryCreate(url, UriKind.Absolute, out var address) ? address.AbsolutePath : url.Split('?', '#')[0], LongestAddress);
    }
}
