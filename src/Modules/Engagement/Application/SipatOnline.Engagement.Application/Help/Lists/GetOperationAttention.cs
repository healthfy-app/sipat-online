using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Engagement.Application.Help.Counters;

namespace SipatOnline.Engagement.Application.Help.Lists;

/// <summary>How many support requests of every company wait for the operation.</summary>
public sealed class GetOperationAttention(HelpAccess access, IHelpQueries queries) : IUseCase<OperationAttentionQuery, HelpOperationAttention>
{
    public async Task<Result<HelpOperationAttention>> HandleAsync(OperationAttentionQuery query, CancellationToken cancellationToken)
    {
        var operation = access.Operation();
        return operation.IsSuccess
            ? Result<HelpOperationAttention>.Success(new HelpOperationAttention(await queries.WaitingAtOperationAsync(cancellationToken)))
            : Result<HelpOperationAttention>.Failure(operation.Error);
    }
}
