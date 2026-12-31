namespace SipatOnline.Api.Middleware.Partners;

/// <summary>
/// What the manager of a partner does inside one of its companies, address by address. Nothing that is not written here
/// opens for them: a new address of the administration is closed to partners until someone decides and writes it down.
/// They build the trainings, take care of people, units and the company's look; they read reports, comments, likes and the
/// company's chat, and what its people asked for help (a forgotten password is asked there), which they close but do not
/// answer. They never answer or moderate comments, never write in the chat, never see the support of SIPAT Online, never
/// demote or remove an administrator, and never touch plan, limit or deadline by hand, nor the operation's screens: a
/// bigger plan they buy, paid at the site's checkout of the company, like its administrator.
/// </summary>
public static class PartnerAllowList
{
    public static readonly IReadOnlySet<string> Doors = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
    {
        // a bigger plan: the site's checkout of this company, paid (the sale lands in the operation's Pendentes)
        "POST /api/admin/renewals",
        // reads
        "GET /api/admin/capabilities",
        "GET /api/admin/team",
        "GET /api/profile/picture/{userId:guid}",
        "GET /api/admin/chat/messages",
        "GET /api/admin/chat/state",
        // what the people asked the administration: read and closed, never answered; the support of SIPAT Online stays out
        "GET /api/admin/help/requests",
        "GET /api/admin/help/requests/{id:long}",
        "POST /api/admin/help/requests/{id:long}/close",
        "GET /api/admin/comments",
        "GET /api/admin/comments/attention",
        "GET /api/admin/video-likes",
        "GET /api/admin/video-likes/comments",
        "GET /api/admin/video-likes/comments/{commentId:long}/likes",
        "GET /api/admin/video-likes/conversation",
        "GET /api/admin/video-likes/given",
        "GET /api/admin/video-likes/people",
        "GET /api/admin/video-likes/watchers",
        "GET /api/admin/learning/certificates",
        "GET /api/admin/learning/certificates/people",
        "GET /api/admin/learning/certificates/people/{participantId:guid}",
        "GET /api/admin/learning/certificates/zip",
        "GET /api/admin/learning/participants/{participantId:guid}/outcomes",
        "GET /api/admin/learning/participants/{participantId:guid}/report",
        "GET /api/admin/learning/participation",
        "GET /api/admin/learning/ranking",
        "GET /api/admin/learning/ranking/as-participant",
        "GET /api/admin/learning/ranking/games",
        "GET /api/admin/learning/ranking/settings",

        // trainings
        "GET /api/admin/sipat-catalog",
        "GET /api/admin/sipat-catalog/courses/{courseId:guid}/cover",
        "GET /api/admin/sipat-plans",
        "GET /api/admin/sipats",
        "GET /api/admin/sipats/ready",
        "GET /api/admin/sipats/{sipatEventId:guid}",
        "GET /api/admin/sipats/{sipatId:guid}/audience",
        "GET /api/admin/sipats/{sipatId:guid}/plan",
        "POST /api/admin/sipats",
        "POST /api/admin/sipats/from-ready",
        "POST /api/admin/sipats/{sipatEventId:guid}/cancel",
        "POST /api/admin/sipats/{sipatEventId:guid}/reactivate",
        "POST /api/admin/sipats/{sipatId:guid}/plan/copy-from/{sourceId:guid}",
        "POST /api/admin/sipats/{sipatId:guid}/plan/launch",
        "POST /api/admin/sipats/{sipatId:guid}/week",
        "PUT /api/admin/sipats/{sipatEventId:guid}",
        "PUT /api/admin/sipats/{sipatId:guid}/audience",
        "PUT /api/admin/sipats/{sipatId:guid}/plan",
        "DELETE /api/admin/sipats/{sipatId:guid}",
        "GET /api/admin/training-editor/courses/{courseId:guid}",
        "GET /api/admin/training-editor/courses/{courseId:guid}/cover",
        "GET /api/admin/training-editor/modules",
        "GET /api/admin/training-editor/sipats/{sipatId:guid}",
        "GET /api/admin/training-editor/videos/{videoId:guid}/file",
        "GET /api/admin/training-editor/videos/{videoId:guid}/thumbnail",
        "POST /api/admin/training-editor/game-images",
        "POST /api/admin/training-editor/modules",
        "POST /api/admin/training-editor/modules/{moduleId:guid}/duplicate",
        "PUT /api/admin/training-editor/courses/{courseId:guid}",
        "PUT /api/admin/training-editor/courses/{courseId:guid}/cover",
        "PUT /api/admin/training-editor/courses/{courseId:guid}/modules",
        "PUT /api/admin/training-editor/courses/{courseId:guid}/structure",
        "PUT /api/admin/training-editor/courses/{courseId:guid}/videos/{videoId:guid}/checkpoints",
        "PUT /api/admin/training-editor/modules/{moduleId:guid}",
        "DELETE /api/admin/training-editor/courses/{courseId:guid}/cover",
        "DELETE /api/admin/training-editor/modules/{moduleId:guid}",
        "GET /api/admin/draws",
        "GET /api/admin/draws/preview",
        "GET /api/admin/draws/{drawId:guid}",
        "GET /api/admin/draws/{drawId:guid}/prizes/{prize:int}/photo",
        "GET /api/admin/draws/{drawId:guid}/record",
        "POST /api/admin/draws",
        "POST /api/admin/draws/{drawId:guid}/cancel",
        "POST /api/admin/draws/{drawId:guid}/publish",
        "POST /api/admin/draws/{drawId:guid}/rounds/{round:int}/pick",
        "POST /api/admin/draws/{drawId:guid}/rounds/{round:int}/skip",

        // the company's own videos
        "GET /api/admin/company-videos",
        "POST /api/admin/company-videos",
        "POST /api/admin/company-videos/external",
        "POST /api/admin/company-videos/terms",
        "POST /api/admin/company-videos/uploads",
        "POST /api/admin/company-videos/uploads/chunked",
        "POST /api/admin/company-videos/uploads/{videoId:guid}/abort",
        "POST /api/admin/company-videos/uploads/{videoId:guid}/complete",
        "POST /api/admin/company-videos/uploads/{videoId:guid}/finish",
        "POST /api/admin/company-videos/uploads/{videoId:guid}/parts",
        "POST /api/admin/company-videos/uploads/{videoId:guid}/parts/list",
        "PUT /api/admin/company-videos/{videoId:guid}",
        "PUT /api/admin/company-videos/{videoId:guid}/thumbnail",
        "DELETE /api/admin/company-videos/{videoId:guid}",
        "DELETE /api/admin/company-videos/{videoId:guid}/thumbnail",

        // people and units (an administrator is invited or promoted, never demoted or removed: see AdministratorTargets)
        "GET /api/admin/users/participants",
        "GET /api/admin/users/participants/profiles",
        "POST /api/admin/users",
        "POST /api/admin/users/import",
        "POST /api/admin/users/coordination",
        "PUT /api/admin/users/placement",
        "PUT /api/admin/users/{userId:guid}/administrator",
        "PUT /api/admin/users/{userId:guid}/coordination",
        "PUT /api/admin/users/{userId:guid}/display-name",
        "PUT /api/admin/users/{userId:guid}/login",
        "PUT /api/admin/users/{userId:guid}/password",
        "PUT /api/admin/users/{userId:guid}/profile",
        "PUT /api/admin/users/{userId:guid}/status",
        "GET /api/admin/registry",
        "GET /api/admin/registry/people",
        "POST /api/admin/registry/audience-count",
        "POST /api/admin/registry/sectors",
        "POST /api/admin/registry/units",
        "POST /api/admin/registry/units/{id:guid}/sectors",
        "PUT /api/admin/registry/sectors/{id:guid}",
        "PUT /api/admin/registry/units/{id:guid}",
        "DELETE /api/admin/registry/sectors/{id:guid}",
        "DELETE /api/admin/registry/units/{id:guid}",
        "DELETE /api/admin/registry/units/{id:guid}/sectors/{sectorId:guid}",
        "GET /api/admin/signup",
        "GET /api/admin/signup/requests",
        "GET /api/admin/signup/requests/clean",
        "GET /api/admin/signup/roster",
        "GET /api/admin/signup/waiting",
        "POST /api/admin/signup/links",
        "POST /api/admin/signup/links/{id:guid}/key",
        "POST /api/admin/signup/links/{id:guid}/trust",
        "POST /api/admin/signup/requests/approve",
        "POST /api/admin/signup/requests/not-mine",
        "POST /api/admin/signup/requests/refuse",
        "POST /api/admin/signup/roster",
        "PUT /api/admin/signup/links/{id:guid}",
        "PUT /api/admin/signup/requests/{id:guid}",
        "DELETE /api/admin/signup/links/{id:guid}",
        "DELETE /api/admin/signup/roster",
        "DELETE /api/admin/signup/roster/{id:guid}",

        // the company's look and certificate
        "GET /api/tenant/branding",
        "PUT /api/tenant/branding/appearance",
        "GET /api/tenant/certificate-template",
        "GET /api/tenant/certificate-template/logo",
        "GET /api/tenant/certificate-template/preview",
        "GET /api/tenant/certificate-template/{templateId:guid}/{slot}",
        "PUT /api/tenant/certificate-template",
    };

    /// <summary>Of these, the person they change may not be an administrator: the partner only adds administrators.</summary>
    public static readonly IReadOnlySet<string> AdministratorTargets = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
    {
        "PUT /api/admin/users/{userId:guid}/coordination",
        "PUT /api/admin/users/{userId:guid}/display-name",
        "PUT /api/admin/users/{userId:guid}/login",
        "PUT /api/admin/users/{userId:guid}/password",
        "PUT /api/admin/users/{userId:guid}/profile",
        "PUT /api/admin/users/{userId:guid}/status",
    };

    public static string KeyOf(string method, string? pattern) => $"{method} /{pattern?.Trim('/')}";
}
