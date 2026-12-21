namespace SipatOnline.Engagement.Application.Chat;

/// <summary>The accounts, companies and groups, as the chat reads them.</summary>
public interface IChatDirectory
{
    /// <summary>The account and the company of the address, in one reading.</summary>
    Task<ChatMember?> MemberAsync(Guid user, Guid tenant, CancellationToken cancellationToken);

    /// <summary>The account, the company of the address and how the person stands in the chat, in one reading.</summary>
    Task<(ChatMember Member, ChatStanding Standing)?> SeatAsync(Guid user, Guid tenant, CancellationToken cancellationToken);

    Task<string?> PictureAsync(Guid user, CancellationToken cancellationToken);

    /// <summary>The unit is of the company of the address, active, and its chat is on.</summary>
    Task<bool> OpenUnitAsync(Guid unit, CancellationToken cancellationToken);

    /// <summary>The person is one this viewer moderates.</summary>
    Task<bool> MayModerateAsync(ChatViewer viewer, Guid user, CancellationToken cancellationToken);
}
