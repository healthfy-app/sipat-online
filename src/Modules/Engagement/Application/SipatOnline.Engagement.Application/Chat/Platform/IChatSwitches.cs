using SipatOnline.BuildingBlocks.Application;
namespace SipatOnline.Engagement.Application.Chat.Platform;

/// <summary>Where the chat and the help are on, as the operation switches them. Changes wait for <see cref="SaveAsync"/>.</summary>
public interface IChatSwitches
{
    /// <summary>Every active company, by name, with its active units.</summary>
    Task<IReadOnlyList<ChatCompanySwitch>> CompaniesAsync(CompanyScope scope, CancellationToken cancellationToken);

    Task<ChatCompany?> CompanyAsync(Guid companyId, CancellationToken cancellationToken);

    Task SetChatAsync(Guid companyId, bool enabled, CancellationToken cancellationToken);

    Task SetHelpAsync(Guid companyId, bool enabled, CancellationToken cancellationToken);

    /// <summary>Whether the unit's chat is on; null when the company has no such unit.</summary>
    Task<bool?> UnitAsync(Guid companyId, Guid unitId, CancellationToken cancellationToken);

    Task SetUnitAsync(Guid companyId, Guid unitId, bool enabled, CancellationToken cancellationToken);

    Task SaveAsync(CancellationToken cancellationToken);
}
