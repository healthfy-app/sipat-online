using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Sipats.Domain.Sipats;

namespace SipatOnline.Sipats.Application.Sipats;

/// <summary>One training of the company, when whoever asks sees it.</summary>
public sealed class GetSipatEvent(ManagedSipatEvents trainings) : IUseCase<GetSipatEventQuery, SipatEvent>
{
    public Task<Result<SipatEvent>> HandleAsync(GetSipatEventQuery query, CancellationToken cancellationToken) =>
        trainings.FindAsync(query.SipatEventId, cancellationToken);
}
