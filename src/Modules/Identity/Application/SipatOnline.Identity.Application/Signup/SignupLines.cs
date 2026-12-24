using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Identity.Application.Signup;

/// <summary>The lines the history keeps about the signup, under the names in <see cref="SignupAuditActions"/>.</summary>
public static class SignupLines
{
    /// <summary>What the history calls someone who asked to come in.</summary>
    public const string Request = "signup_request";

    public static AuditRecord SignupRequest(this AuditLines lines, string action, Guid requestId) => lines.Here(action, Request, requestId);

    /// <summary>The HR list; the subject says how many lines changed, or which one.</summary>
    public static AuditRecord SignupRoster(this AuditLines lines, string action, string subject) => lines.Here(action, "signup_roster", subject);

    /// <summary>A link, or the door of the login page.</summary>
    public static AuditRecord SignupLink(this AuditLines lines, TenantId company, string action, Guid linkId) => lines.In(company, action, "signup_link", linkId);
}
