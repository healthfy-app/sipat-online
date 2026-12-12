using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.BuildingBlocks.Application;

/// <summary>
/// One action of the system, one class: it takes the request, applies the rule and answers with a result. A refusal is
/// a result with an error, never an exception.
/// </summary>
public interface IUseCase<in TRequest, TResponse> where TResponse : notnull
{
    Task<Result<TResponse>> HandleAsync(TRequest request, CancellationToken cancellationToken);
}
