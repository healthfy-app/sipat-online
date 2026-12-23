using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Catalog;
using SipatOnline.Learning.Application.Distribution;
using SipatOnline.Learning.Application.Programs;
using SipatOnline.Learning.Domain.Programs;

namespace SipatOnline.Learning.Infrastructure.Programs;

public sealed class ProgramDeliveryAdapter(DayDelivery distribution) : IProgramDelivery
{
    public Task<Result<ProgramApplication>> ApplyDaysAsync(
        Guid tenantId, Guid sipatId, IReadOnlyList<ProgramDay> days, Guid courseId, CancellationToken cancellationToken) =>
        distribution.ApplyDaysAsync(tenantId, sipatId, days, sipatId, "learning.sipat.launched", "sipat_event", cancellationToken, courseId);
}
