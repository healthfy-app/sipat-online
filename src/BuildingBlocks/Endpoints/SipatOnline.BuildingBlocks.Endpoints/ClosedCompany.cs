using System.Globalization;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Application.Plans;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.BuildingBlocks.Endpoints;

/// <summary>
/// The door of a company whose last open day has passed. Only its administrators come in, and only to read; the operation
/// never reaches this rule. A new route is refused here until it is written in one of the lists below, with a test.
/// </summary>
public static class ClosedCompany
{
    public const string Code = CompanyAccess.ClosedCode;

    /// <summary>What stops for whoever is not signed in: the signup and the invitations. The login stays, for the administrators.</summary>
    public static IReadOnlyList<string> VisitorsRefused { get; } =
    [
        "GET /api/signup/available",
        "POST /api/signup/open",
        "POST /api/signup/register",
    ];

    /// <summary>All a collaborator or a coordinator still does: leave, with the token that leaving needs.</summary>
    public static IReadOnlyList<string> CollaboratorsLet { get; } =
    [
        "POST /api/identity/logout",
        "GET /api/identity/antiforgery",
    ];

    /// <summary>The writes an administrator still makes. Everything else they change is refused.</summary>
    public static IReadOnlyList<string> AdministratorWrites { get; } =
    [
        // leaving
        "POST /api/identity/logout",
        // the chat; it sends nothing before its notice is accepted
        "POST /api/chat/messages",
        "POST /api/chat/read",
        "POST /api/chat/accept",
        // asking SIPAT Online for help, and going on with what was asked
        "POST /api/admin/help/support",
        "POST /api/admin/help/support/{id:long}/messages",
        "POST /api/admin/help/support/{id:long}/read",
        "POST /api/admin/help/support/{id:long}/close",
        // asking for another SIPAT
        "POST /api/admin/renewals",
    ];

    /// <summary>
    /// The participant's side of an administrator closes like everybody's: their trainings and the home under /api/learning/tracks
    /// and /api/learning/home, and the videos under /api/learning/lessons. The panel's reports live under /api/admin/learning and
    /// stay; so do the other reads under /api/learning the panel uses (a certificate's PDF, the ranking).
    /// </summary>
    private static readonly PathString[] ParticipantSide = ["/api/learning/tracks", "/api/learning/home", "/api/learning/lessons"];

    private static readonly PathString Api = "/api";

    /// <summary>Whether the request goes on in a closed company. Pages outside /api always load: the screen shows why.</summary>
    public static bool Lets(string method, PathString path, bool signedIn, bool administrator)
    {
        if (!path.StartsWithSegments(Api, StringComparison.OrdinalIgnoreCase)) return true;
        if (!signedIn) return !Listed(VisitorsRefused, method, path);
        if (!administrator) return Listed(CollaboratorsLet, method, path);
        if (ParticipantSide.Any(side => path.StartsWithSegments(side, StringComparison.OrdinalIgnoreCase))) return false;
        return !HttpWrites.IsWrite(method) || Listed(AdministratorWrites, method, path);
    }

    /// <summary>The refusal, shaped like the plan's: 403, the code, the last open day as yyyy-MM-dd and the company's name.</summary>
    public static IResult Refused(DateOnly until, string company) => Results.Problem(
        statusCode: StatusCodes.Status403Forbidden,
        title: Code,
        detail: CompanyAccess.ClosedMessage(until, company),
        extensions: new Dictionary<string, object?>
        {
            ["code"] = Code,
            ["accessUntil"] = until.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
            ["company"] = company
        });

    /// <summary>The refusal for the company of the request when it is closed today; null while it is open, or with no company.</summary>
    public static async Task<IResult?> RefusalAsync(HttpContext context)
    {
        var services = context.RequestServices;
        if (services.GetRequiredService<ITenantContext>().CurrentTenantId is not { IsEmpty: false } company) return null;
        var reader = services.GetRequiredService<ICompanyAccessReader>();
        var access = await reader.GetAsync(company.Value, context.RequestAborted);
        if (!access.IsClosed(Brasilia.Today(services.GetRequiredService<TimeProvider>()))) return null;
        return Refused(access.Until!.Value, await reader.NameAsync(company.Value, context.RequestAborted));
    }

    /// <summary>
    /// Whether a line of the list ("METHOD /path", as the route is written) is this request. A segment in braces is any one
    /// segment; a slash at the end does not count.
    /// </summary>
    private static bool Listed(IReadOnlyList<string> list, string method, PathString path)
    {
        var segments = path.Value!.TrimEnd('/').Split('/');
        return list.Any(line =>
        {
            var space = line.IndexOf(' ', StringComparison.Ordinal);
            var template = line[(space + 1)..].Split('/');
            return line[..space].Equals(method, StringComparison.OrdinalIgnoreCase) && template.Length == segments.Length &&
                template.Zip(segments).All(pair => pair.First.StartsWith('{')
                    ? pair.Second.Length > 0
                    : pair.First.Equals(pair.Second, StringComparison.OrdinalIgnoreCase));
        });
    }
}
