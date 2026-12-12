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

/// <summary>The operation's door to one company's learning: who may pass, and what the company has published.</summary>
public sealed class CompanyLearningAccess(PlatformDbContext db, ICurrentActor actor, ITenantContext context)
{
    private bool Authorized => actor.IsInRole(PlatformRoles.PlatformOperator) && context.CurrentTenantId is null;

    public async Task<Result<CompanyLearningCatalog>> GetAsync(Guid tenantId, CancellationToken token)
    {
        if (!Authorized) return DistributionErrors.Failure<CompanyLearningCatalog>("learning.forbidden", "Acesso restrito à operação.");
        if (!await db.Tenants.AnyAsync(item => item.Id == tenantId && item.IsActive, token))
            return DistributionErrors.Failure<CompanyLearningCatalog>("learning.company_not_found", "Empresa não encontrada.");
        var events = await db.SipatEvents.AsNoTracking().OfCompany(tenantId).Where(item => item.Status == SipatEventStatus.Published)
            .OrderBy(item => item.Title).Select(item => new DistributionEvent(item.Id, item.Title)).ToArrayAsync(token);
        var courses = await db.LearningTracks.AsNoTracking().OfCompany(tenantId)
            .OrderBy(item => item.Title).Select(item => new DistributionCourse(item.Id, item.SourceCourseId, item.Title, item.SipatEventId)).ToArrayAsync(token);
        return Result<CompanyLearningCatalog>.Success(new(events, courses));
    }
}
