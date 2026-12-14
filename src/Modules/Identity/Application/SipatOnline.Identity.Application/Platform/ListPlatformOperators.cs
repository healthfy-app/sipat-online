using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Identity.Application.Platform;

/// <summary>Who is of the operation, for the operation.</summary>
public sealed class ListPlatformOperators(PlatformOperatorCheck operation, IPlatformOperatorStore operators)
    : IUseCase<ListPlatformOperatorsQuery, IReadOnlyList<PlatformOperator>>
{
    public async Task<Result<IReadOnlyList<PlatformOperator>>> HandleAsync(ListPlatformOperatorsQuery query, CancellationToken cancellationToken) =>
        operation.Allowed
            ? Result<IReadOnlyList<PlatformOperator>>.Success(await operators.ListAsync(cancellationToken))
            : Result<IReadOnlyList<PlatformOperator>>.Failure(PlatformOperatorErrors.Forbidden);
}
