using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Sipats.Application.TrainingLinks;

/// <summary>
/// A training link made on the operation's address (copied there before it was fixed) names a training but not its company:
/// this says which company's address it lives on, so the page can send the person there. Anyone may ask: the id cannot be
/// guessed, and only a training that is out for its participants has an answer.
/// </summary>
public sealed class GetTrainingAddress(ITrainingAddresses addresses) : IUseCase<GetTrainingAddressQuery, TrainingAddress>
{
    public async Task<Result<TrainingAddress>> HandleAsync(GetTrainingAddressQuery query, CancellationToken cancellationToken) =>
        await addresses.CompanyKeyAsync(query.SipatEventId, cancellationToken) is { } key
            ? Result<TrainingAddress>.Success(new TrainingAddress(key))
            : SipatsErrors.NotFound;
}
