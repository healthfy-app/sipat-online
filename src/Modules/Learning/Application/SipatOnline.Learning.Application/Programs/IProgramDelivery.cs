using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Catalog;
using SipatOnline.Learning.Domain.Programs;

namespace SipatOnline.Learning.Application.Programs;

/// <summary>Delivers the days of a training to its participants.</summary>
public interface IProgramDelivery
{
    Task<Result<ProgramApplication>> ApplyDaysAsync(
        Guid tenantId, Guid sipatId, IReadOnlyList<ProgramDay> days, Guid courseId, CancellationToken cancellationToken);
}
