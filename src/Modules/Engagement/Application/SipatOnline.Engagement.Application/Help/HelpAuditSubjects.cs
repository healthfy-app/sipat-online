using System.Globalization;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Engagement.Domain.Help;

namespace SipatOnline.Engagement.Application.Help;

/// <summary>What the lines of the help are about.</summary>
internal static class HelpAuditSubjects
{
    /// <summary>In the company that asked: the operation reads and answers from its own address.</summary>
    public static AuditRecord OnRequest(this AuditLines lines, string action, HelpRequest request) =>
        lines.In(new TenantId(request.TenantId), action, "help-request", request.Id.ToString(CultureInfo.InvariantCulture));

    /// <summary>The frequent questions are the same for every company, so their lines are of none.</summary>
    public static AuditRecord OnArticle(this AuditLines lines, string action, Guid article) => lines.In(null, action, "help-article", article);

    public static AuditRecord OnFaq(this AuditLines lines, string action) => lines.In(null, action, "help-faq", "all");
}
