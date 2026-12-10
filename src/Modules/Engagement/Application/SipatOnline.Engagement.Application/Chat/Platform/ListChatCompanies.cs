using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Engagement.Domain.Chat;

namespace SipatOnline.Engagement.Application.Chat.Platform;

public sealed class ListChatCompanies(ChatOperation operation, IChatSwitches switches) : IUseCase<ChatCompaniesQuery, IReadOnlyList<ChatCompanySwitch>>
{
    public async Task<Result<IReadOnlyList<ChatCompanySwitch>>> HandleAsync(ChatCompaniesQuery query, CancellationToken cancellationToken)
    {
        var who = operation.Who(ChatErrors.OperationSwitches);
        return who.IsSuccess
            ? Result<IReadOnlyList<ChatCompanySwitch>>.Success(await switches.CompaniesAsync(cancellationToken))
            : Result<IReadOnlyList<ChatCompanySwitch>>.Failure(who.Error);
    }
}
