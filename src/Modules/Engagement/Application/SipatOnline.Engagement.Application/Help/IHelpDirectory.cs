using SipatOnline.Engagement.Domain.Help;

namespace SipatOnline.Engagement.Application.Help;

/// <summary>What the help reads of the rest of the platform: the account, the company, and the names of where someone was.</summary>
public interface IHelpDirectory
{
    Task<HelpMember?> MemberAsync(Guid user, CancellationToken cancellationToken);

    /// <summary>Whether the company is active and lets its people ask its administration.</summary>
    Task<bool> EnabledAsync(Guid tenant, CancellationToken cancellationToken);

    /// <summary>The name of where the person was; a day or a training only when it is of the company.</summary>
    Task<string?> PlaceNameAsync(HelpPlace place, CancellationToken cancellationToken);
}
