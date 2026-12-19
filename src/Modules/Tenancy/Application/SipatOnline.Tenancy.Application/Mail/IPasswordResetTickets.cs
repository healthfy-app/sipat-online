namespace SipatOnline.Tenancy.Application.Mail;

/// <summary>Makes the link of a forgotten password at the moment its e-mail leaves, so the time it lasts counts from there.</summary>
public interface IPasswordResetTickets
{
    /// <summary>Null when the account is gone, stopped, has no e-mail any more or its company is not active.</summary>
    Task<PasswordResetTicket?> IssueAsync(Guid userId, CancellationToken cancellationToken);
}
