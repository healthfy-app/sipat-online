using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Api.Endpoints.ClientError;

/// <summary>
/// One line in the log for what the content policy would block, beside the browsers' errors: with nobody hearing them, the
/// policy could never be turned on for real. Only the origin and the path of an address are kept: a signed link has its key in the query.
/// </summary>
public sealed class ReportCspViolation(IUseCase<ClientErrorReport, Done> errors) : IUseCase<CspReport, Done>
{
    private const string Kind = "csp";

    public Task<Result<Done>> HandleAsync(CspReport report, CancellationToken cancellationToken) =>
        report.Violation is { } violation
            ? errors.HandleAsync(
                new ClientErrorReport(Kind, $"{violation.Directive ?? violation.Violated}: {Bare(violation.Blocked)}", violation.Document, Bare(violation.Source), Stack: null),
                cancellationToken)
            : Task.FromResult(Done.Success);

    /// <summary>"inline", "eval", "data" and the like come as they are.</summary>
    private static string? Bare(string? address) =>
        Uri.TryCreate(address, UriKind.Absolute, out var uri) && uri.IsAbsoluteUri && uri.Host.Length > 0
            ? uri.GetLeftPart(UriPartial.Path)
            : address?.Split('?', '#')[0];
}
