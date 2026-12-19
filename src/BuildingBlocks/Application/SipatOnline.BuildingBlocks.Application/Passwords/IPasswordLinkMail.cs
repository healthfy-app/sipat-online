namespace SipatOnline.BuildingBlocks.Application.Passwords;

/// <summary>
/// The e-mail with the link to choose a new password, for an account that has an e-mail. Asked again a moment later for the
/// same account, it is still one e-mail: nobody fills a colleague's inbox.
/// </summary>
public interface IPasswordLinkMail
{
    Task AskAsync(Guid userId, CancellationToken cancellationToken);
}
