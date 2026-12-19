using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Engagement.Domain.Chat;

namespace SipatOnline.Engagement.Application.Chat.Platform;

/// <summary>
/// The companies whose chat who asks reads, with where it is on: every company for the operation, a partner's companies
/// for the partner (which only reads them). Turning it on and off stays the operation's.
/// </summary>
public sealed class ListChatCompanies(ICompanyAudience audience, IChatSwitches switches) : IUseCase<ChatCompaniesQuery, IReadOnlyList<ChatCompanySwitch>>
{
    public async Task<Result<IReadOnlyList<ChatCompanySwitch>>> HandleAsync(ChatCompaniesQuery query, CancellationToken cancellationToken) =>
        await audience.ScopeAsync(cancellationToken) is { } scope
            ? Result<IReadOnlyList<ChatCompanySwitch>>.Success(await switches.CompaniesAsync(scope, cancellationToken))
            : Result<IReadOnlyList<ChatCompanySwitch>>.Failure(ChatErrors.OperationSwitches);
}
