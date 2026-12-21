using Microsoft.AspNetCore.Http;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.BuildingBlocks.Endpoints;

/// <summary>
/// Which status a group of routes gives each refusal, when it is not the one its kind says. The rules are read in the
/// order they were added and the first that names the error decides; an error no rule names gets the table's own
/// answer. The body of the answer is always <see cref="ErrorResults.Problem(DomainError, int)"/>.
/// </summary>
public sealed class ErrorStatuses
{
    private readonly IReadOnlyList<Func<DomainError, int?>> rules;
    private readonly Func<DomainError, int> otherwise;

    private ErrorStatuses(IReadOnlyList<Func<DomainError, int?>> rules, Func<DomainError, int> otherwise)
    {
        this.rules = rules;
        this.otherwise = otherwise;
    }

    /// <summary>Every refusal by its kind, as <see cref="ErrorResults.Problem(DomainError)"/> answers.</summary>
    public static ErrorStatuses ByKind { get; } = new([], error => ErrorResults.StatusOf(error.Kind));

    /// <summary>A table where whatever no rule names is a bad request, as the routes written before the kinds answer.</summary>
    public static ErrorStatuses BadRequestOtherwise { get; } = new([], _ => StatusCodes.Status400BadRequest);

    /// <summary>These codes get <paramref name="statusCode"/>.</summary>
    public ErrorStatuses Codes(int statusCode, params string[] codes)
    {
        var named = codes.ToHashSet(StringComparer.Ordinal);
        return When(error => named.Contains(error.Code), statusCode);
    }

    /// <summary>The codes that end with <paramref name="suffix"/> get <paramref name="statusCode"/>.</summary>
    public ErrorStatuses EndingWith(string suffix, int statusCode) =>
        When(error => error.Code.EndsWith(suffix, StringComparison.Ordinal), statusCode);

    /// <summary>The refusals that <paramref name="matches"/> names get <paramref name="statusCode"/>.</summary>
    public ErrorStatuses When(Func<DomainError, bool> matches, int statusCode) =>
        new([.. rules, error => matches(error) ? statusCode : null], otherwise);

    public int StatusOf(DomainError error)
    {
        foreach (var rule in rules)
        {
            if (rule(error) is { } statusCode) return statusCode;
        }

        return otherwise(error);
    }

    /// <summary>The answer to the refusal: the status of this table, the body of every route.</summary>
    public IResult Problem(DomainError error) => ErrorResults.Problem(error, StatusOf(error));
}
