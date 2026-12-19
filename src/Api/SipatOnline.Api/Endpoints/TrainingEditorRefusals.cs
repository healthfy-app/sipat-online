namespace SipatOnline.Api.Endpoints;

/// <summary>How the video editor and the company's videos say no.</summary>
public static partial class PlatformCourseCatalogEndpoints
{
    /// <summary>
    /// A training that ended, in a company with a term, is seen and not changed (<see cref="TrainingWindow"/>); the
    /// operation passes. Null when the change may go on.
    /// </summary>
    private static async Task<IResult?> RefuseEndedAsync(HttpContext context, TrainingNeed need, DateTimeOffset endsAt, CancellationToken token)
    {
        if (need == TrainingNeed.View) return null;
        var window = context.RequestServices.GetRequiredService<TrainingWindow>();
        return await window.RefuseChangeAsync(endsAt, token) is { } ended ? ErrorResults.Problem(ended) : null;
    }

    private static IResult Denied(int status, string code, string message) =>
        Results.Problem(statusCode: status, title: code, detail: message, extensions: new Dictionary<string, object?> { ["code"] = code });
}
