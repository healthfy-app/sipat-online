using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Application.Passwords;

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
    ISignupArrival arrival,
    SignupReceipts receipts)
{
    /// <summary>How many logins made from the name are tried before the answer is to try again in a while.</summary>
    private const int LoginTries = 8;

    public async Task<Result<SignupReceipt>> EnrollAsync(SignupLinkState link, SignupCandidate candidate, string password, string receipt,
        CancellationToken cancellationToken)
    {
        var tenant = link.TenantId;
        // before any row is held: the hashing is the slow part
        var hash = await passwords.HashAsync(password, cancellationToken);
        // the first one to ask by the door finds it as it comes, and from then on it has a row to be held
        if (link.AtLogin) link = await finder.KeptDoorAsync(tenant, cancellationToken);

        for (var attempt = 0; ; attempt++)
        {
            var saved = await writer.SaveAsync(link, candidate, hash, receipt, cancellationToken);
            if (!saved.IsSuccess) return Result<SignupReceipt>.Failure(saved.Error);
            if (saved.Value.Outcome == SignupSaveOutcome.Saved) return await FinishAsync(tenant, receipt, saved.Value.UserId, cancellationToken);
            // the same device sent the form twice at once: the other one is in
            if (saved.Value.Outcome == SignupSaveOutcome.ReceiptTaken && await receipts.ReceiptAsync(tenant, receipt, cancellationToken) is { } twice)
                return Result<SignupReceipt>.Success(twice);
            if (candidate.Login is not null)
                return Result<SignupReceipt>.Failure(await people.RefusalAsync(link, candidate.Person, false, cancellationToken) ?? SignupErrors.Waiting);
            if (attempt >= LoginTries) return Result<SignupReceipt>.Failure(SignupErrors.Busy);
        }
    }

    private async Task<Result<SignupReceipt>> FinishAsync(TenantId tenant, string receipt, Guid? userId, CancellationToken cancellationToken)
    {
        if (userId is { } user) await arrival.ArrivedAsync(tenant, user, cancellationToken);
        return await receipts.ReceiptAsync(tenant, receipt, cancellationToken) is { } answer
            ? Result<SignupReceipt>.Success(answer) : Result<SignupReceipt>.Failure(SignupErrors.Failed);
    }
}
