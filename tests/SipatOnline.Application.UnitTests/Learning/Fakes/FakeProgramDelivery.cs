using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Catalog;
using SipatOnline.Learning.Application.Programs;
using SipatOnline.Learning.Domain.Programs;

namespace SipatOnline.Application.UnitTests.Learning.Fakes;

/// <summary>Delivers the days to nobody, and notes it in the journal.</summary>
internal sealed class FakeProgramDelivery(List<string> journal, DomainError? refused = null) : IProgramDelivery
{
    /// <summary>The days delivered last; null while none was.</summary>
    public IReadOnlyList<ProgramDay>? Days { get; private set; }

    public Task<Result<ProgramApplication>> ApplyDaysAsync(
        Guid tenantId, Guid sipatId, IReadOnlyList<ProgramDay> days, Guid courseId, CancellationToken cancellationToken)
    {
        journal.Add("deliver");
        Days = days;
        return Task.FromResult(refused is { } error ? error : Result<ProgramApplication>.Success(new ProgramApplication(days.Count, 0, 0, 0)));
    }
}
