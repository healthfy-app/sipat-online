namespace SipatOnline.Identity.Application.Sessions;

/// <summary>The people who signed up by the company's link and were not let in yet.</summary>
public interface IPendingSignups
{
    /// <summary>True only for the login and the password of a signup still waiting in the company of the request.</summary>
    Task<bool> IsWaitingAsync(string? loginIdentifier, string? password, CancellationToken cancellationToken);
}
