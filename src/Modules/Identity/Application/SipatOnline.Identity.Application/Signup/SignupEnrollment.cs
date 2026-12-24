using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Application.Passwords;
using SipatOnline.Identity.Domain.Signup.Links;

namespace SipatOnline.Identity.Application.Signup;

/// <summary>
/// The request saved, and the answer the device keeps. The login made from a name is drawn with the link's row held, so
/// who signs up by the same link never disputes one; by another link, or the HR sheet at the same moment, it can be taken
/// in between: the next one is tried.
/// </summary>
public sealed class SignupEnrollment(
    IPasswordRules passwords,
    SignupLinkFinder finder,
    SignupEntryWriter writer,
    SignupPersonCheck people,
    SignupReceipts receipts)
{
    /// <summary>How many logins made from the name are tried before the answer is to try again in a while.</summary>
    private const int LoginTries = 8;

    public async Task<Result<SignupReceipt>> EnrollAsync(SignupLinkRecord link, SignupCandidate candidate, string password, string receipt,
        CancellationToken cancellationToken)
    {
        // before any row is held: the hashing is the slow part
        var hash = await passwords.HashAsync(password, cancellationToken);
        // the first one to ask by the door finds it as it comes, and from then on it has a row to be held
        if (link.AtLogin) link = await finder.KeptDoorAsync(link.TenantId, cancellationToken);

        for (var attempt = 0; ; attempt++)
        {
            var saved = await writer.SaveAsync(link, candidate, hash, receipt, cancellationToken);
            // the same device sent the form twice at once: the answer is the one of the send that got in
            var sent = saved.IsSuccess || saved.Error == SignupErrors.ReceiptTaken;
            if (sent && await receipts.ReceiptAsync(link.TenantId, receipt, cancellationToken) is { } answer) return Result<SignupReceipt>.Success(answer);
            if (saved.IsSuccess) return SignupErrors.Failed;
            if (!sent && saved.Error != SignupErrors.LoginTaken) return saved.Error;
            if (candidate.Login is not null) return await people.RefusalAsync(link, candidate.Person, false, cancellationToken) ?? SignupErrors.Waiting;
            if (attempt >= LoginTries) return SignupErrors.Busy;
        }
    }
}
