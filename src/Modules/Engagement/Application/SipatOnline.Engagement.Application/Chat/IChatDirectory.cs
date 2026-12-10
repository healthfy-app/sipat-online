namespace SipatOnline.Engagement.Application.Chat;

/// <summary>The accounts, companies and groups, as the chat reads them.</summary>
public interface IChatDirectory
{
    Task<ChatMember?> MemberAsync(Guid user, CancellationToken cancellationToken);

    Task<ChatCompany?> CompanyAsync(Guid tenant, CancellationToken cancellationToken);

    Task<string?> PictureAsync(Guid user, CancellationToken cancellationToken);

    /// <summary>The groups the viewer is in: the general one first, then the units by name.</summary>
    Task<IReadOnlyList<(Guid? Unit, string Name)>> GroupsAsync(ChatViewer viewer, CancellationToken cancellationToken);

    /// <summary>The unit is of the company of the address, active, and its chat is on.</summary>
    Task<bool> OpenUnitAsync(Guid unit, CancellationToken cancellationToken);

    /// <summary>The person is one this viewer moderates.</summary>
    Task<bool> MayModerateAsync(ChatViewer viewer, Guid user, CancellationToken cancellationToken);
}
