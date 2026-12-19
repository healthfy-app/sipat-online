namespace SipatOnline.BuildingBlocks.Application.Passwords;

/// <summary>
/// Someone with no e-mail forgot the password: who takes care of their account hears of it. A collaborator's request goes
/// to the administration of the company; an administrator's goes to the operation.
/// </summary>
public interface IPasswordHelp
{
    Task AskAsync(Guid tenantId, Guid userId, bool administrator, CancellationToken cancellationToken);
}
