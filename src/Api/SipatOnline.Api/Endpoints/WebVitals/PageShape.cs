using System.Text.RegularExpressions;

namespace SipatOnline.Api.Endpoints.WebVitals;

/// <summary>
/// The page as the browser shaped it (see vitals.ts), checked again here: up to four parts of lower-case letters,
/// digits and hyphens, or {id}. Anything else is "other", so a made-up address cannot fill the dashboard.
/// </summary>
internal static partial class PageShape
{
    private const string Other = "other";

    private const int Longest = 120;

    public static string Of(string? page) =>
        !string.IsNullOrEmpty(page) && page.Length <= Longest && (page == "/" || Known().IsMatch(page)) ? page : Other;

    [GeneratedRegex(@"^(/([a-z0-9-]{1,40}|\{id\})){1,4}$")]
    private static partial Regex Known();
}
