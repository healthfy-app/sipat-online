using System.Globalization;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Application.Plans;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.BuildingBlocks.Endpoints;

/// <summary>
/// The door of a company whose last open day has passed. Its administrators come in only to read, and everybody else only
/// for their own certificates; the operation never reaches this rule. A new route is refused here until it is written in one of the lists below, with a test.
/// </summary>
public static class ClosedCompany
{
    public const string Code = CompanyAccess.ClosedCode;

    /// <summary>
    /// What answers anyone, signed in or not, as it does to someone who never signed in: the look of the login page and the
    /// page's error and speed reports. They tell nothing the public login page does not show.
    /// </summary>
    public static IReadOnlyList<string> EveryoneLet { get; } =
    [
        "GET /api/tenant/branding",
        "GET /api/tenant/logo/{key}",
        "GET /api/tenant/banner/{key}",
        "POST /api/client-errors",
        "POST /api/client-vitals",
    ];

    /// <summary>What stops for whoever is not signed in: the signup and the invitations. The login stays, for the administrators.</summary>
    public static IReadOnlyList<string> VisitorsRefused { get; } =
    [
        "GET /api/signup/available",
        "POST /api/signup/open",
        "POST /api/signup/register",
    ];

    /// <summary>
    /// All a collaborator or a coordinator still does: come in and leave, and see, issue and download their own certificates.
    /// The proof of the SIPAT they took is theirs for good.
    /// </summary>
    public static IReadOnlyList<string> CollaboratorsLet { get; } =
    [
        "GET /api/identity/session",
        "POST /api/identity/logout",
        "GET /api/identity/antiforgery",
        "GET /api/learning/certificates",
        "GET /api/learning/certificates/{certificateId:guid}/pdf",
        "POST /api/learning/sipats/{sipatId:guid}/certificate",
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

    // the lists above, read once: a closed company's door runs on every request
    private static readonly Door[] Everyone = Doors(EveryoneLet);
    private static readonly Door[] Visitors = Doors(VisitorsRefused);
    private static readonly Door[] Collaborators = Doors(CollaboratorsLet);
    private static readonly Door[] Administrators = Doors(AdministratorWrites);

    /// <summary>Whether the request goes on in a closed company. Pages outside /api always load: the screen shows why.</summary>
    public static bool Lets(string method, PathString path, bool signedIn, bool administrator)
    {
        if (!path.StartsWithSegments(Api, StringComparison.OrdinalIgnoreCase)) return true;
        var segments = path.Value!.TrimEnd('/').Split('/');
        if (Listed(Everyone, method, segments)) return true;
        if (!signedIn) return !Listed(Visitors, method, segments);
        if (!administrator) return Listed(Collaborators, method, segments);
        if (ParticipantSide.Any(side => path.StartsWithSegments(side, StringComparison.OrdinalIgnoreCase))) return false;
        return !HttpWrites.IsWrite(method) || Listed(Administrators, method, segments);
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

    /// <summary>Whether one of the doors is this request (its path already split, without the slash at the end).</summary>
    private static bool Listed(Door[] doors, string method, string[] segments)
    {
        foreach (var door in doors)
            if (door.Opens(method, segments)) return true;
        return false;
    }

    private static Door[] Doors(IReadOnlyList<string> lines) => [.. lines.Select(Door.Of)];

    /// <summary>A line of a list ("METHOD /path", as the route is written). A segment in braces is any one segment.</summary>
    private sealed record Door(string Method, string[] Template)
    {
        public static Door Of(string line)
        {
            var space = line.IndexOf(' ', StringComparison.Ordinal);
            return new Door(line[..space], line[(space + 1)..].Split('/'));
        }

        public bool Opens(string method, string[] segments)
        {
            if (!Method.Equals(method, StringComparison.OrdinalIgnoreCase) || Template.Length != segments.Length) return false;
            for (var index = 0; index < segments.Length; index++)
            {
                var expected = Template[index];
                if (expected.StartsWith('{') ? segments[index].Length == 0 : !expected.Equals(segments[index], StringComparison.OrdinalIgnoreCase))
                    return false;
            }

            return true;
        }
    }
}
