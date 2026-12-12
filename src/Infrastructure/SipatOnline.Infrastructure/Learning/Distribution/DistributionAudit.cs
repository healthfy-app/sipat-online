using System.Globalization;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application;
using SipatOnline.Learning.Application.Catalog;
using SipatOnline.Learning.Domain.Assignments;
using SipatOnline.Learning.Domain.Tracks;
using SipatOnline.Sipats.Domain.Sipats;

namespace SipatOnline.Infrastructure.Learning;

/// <summary>Who changes a company's learning, and when, for the audit trail.</summary>
public sealed class DistributionAudit(IAuditTrail audit, ICurrentActor actor, TimeProvider clock)
{
    public string? UserId => actor.UserId;

    public DateTimeOffset Now => clock.GetUtcNow();

    public Task WriteAsync(AuditRecord record, CancellationToken token) => audit.WriteAsync(record, token);
}
