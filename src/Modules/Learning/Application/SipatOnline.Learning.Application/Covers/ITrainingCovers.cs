using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Catalog.Covers;

namespace SipatOnline.Learning.Application.Covers;

/// <summary>The pictures of a company's trainings.</summary>
public interface ITrainingCovers
{
    /// <summary>The picture of the training now, as the company's "Conteúdos" shows it; null without one.</summary>
    Task<PlatformCourseCover?> OfTrainingAsync(TenantId tenantId, Guid sipatId, CancellationToken token);
}
