using SipatOnline.BuildingBlocks.Application;
using SipatOnline.Sipats.Domain.Sipats;

namespace SipatOnline.Sipats.Application.Sipats;

/// <summary>The lines the history keeps about trainings, under the names in <see cref="SipatAuditActions"/>.</summary>
public static class SipatLines
{
    public static AuditRecord Training(this AuditLines lines, string action, SipatEvent training) =>
        lines.In(training.TenantId, action, "sipat", training.Id);
}
