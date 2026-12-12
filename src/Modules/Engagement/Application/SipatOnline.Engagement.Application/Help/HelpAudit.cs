using System.Globalization;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Engagement.Domain.Help;

namespace SipatOnline.Engagement.Application.Help;

/// <summary>What the help leaves in the history: a request opened, answered or closed, and a frequent question saved or removed.</summary>
public sealed class HelpAudit(IAuditTrail audit, TimeProvider clock)
{
    public Task RequestAsync(Guid by, HelpRequest request, string what, CancellationToken cancellationToken) =>
        audit.WriteAsync(new AuditRecord(by.ToString("D"), new TenantId(request.TenantId), $"help.{(request.ToOperation ? "support" : "request")}.{what}",
            "help-request", request.Id.ToString(CultureInfo.InvariantCulture), clock.GetUtcNow()), cancellationToken);

    public Task ArticleAsync(Guid by, string action, Guid article, CancellationToken cancellationToken) =>
        audit.WriteAsync(new AuditRecord(by.ToString("D"), null, action, "help-article", article.ToString("D"), clock.GetUtcNow()), cancellationToken);
}
