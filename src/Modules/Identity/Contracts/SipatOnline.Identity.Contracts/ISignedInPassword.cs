namespace SipatOnline.Identity.Contracts;

/// <summary>The password of who is signed in, asked again before what an open session alone must not do.</summary>
public interface ISignedInPassword
{
    /// <summary>Whether it is theirs. Wrong ones count as they do in the login: too many of them lock the account.</summary>
    Task<bool> IsRightAsync(string? userId, string? password, CancellationToken cancellationToken);
}
