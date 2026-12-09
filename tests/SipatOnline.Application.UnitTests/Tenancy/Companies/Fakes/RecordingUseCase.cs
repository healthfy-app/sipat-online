using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Application.UnitTests.Tenancy.Companies.Fakes;

/// <summary>A use case that answers as it is told, keeps what it was asked and notes its name in the shared journal.</summary>
internal sealed class RecordingUseCase<TRequest, TResponse>(string name, List<string> journal, Func<TRequest, Result<TResponse>> answer)
    : IUseCase<TRequest, TResponse>
    where TResponse : notnull
{
    public List<TRequest> Calls { get; } = [];

    public Task<Result<TResponse>> HandleAsync(TRequest request, CancellationToken cancellationToken)
    {
        journal.Add(name);
        Calls.Add(request);
        return Task.FromResult(answer(request));
    }
}
