using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Engagement.Domain.Chat;

namespace SipatOnline.Engagement.Application.Chat.Platform;

/// <summary>Where the chat and the help are on, as the operation switches them. Each switch says whether it moved: false when it already was so.</summary>
public interface IChatSwitches
{
    /// <summary>Every active company of the scope, by name, with its active units.</summary>
    Task<IReadOnlyList<ChatCompanySwitch>> CompaniesAsync(CompanyScope scope, CancellationToken cancellationToken);

    Task<ChatCompany?> CompanyAsync(Guid companyId, CancellationToken cancellationToken);

    Task<bool> HasUnitAsync(Guid companyId, Guid unitId, CancellationToken cancellationToken);

    Task<bool> SetChatAsync(Guid companyId, bool enabled, CancellationToken cancellationToken);

    Task<bool> SetHelpAsync(Guid companyId, bool enabled, CancellationToken cancellationToken);

    Task<bool> SetUnitAsync(Guid companyId, Guid unitId, bool enabled, CancellationToken cancellationToken);
}
