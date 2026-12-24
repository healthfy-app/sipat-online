using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Domain.Signup;

namespace SipatOnline.Identity.Application.Signup;

/// <summary>
/// Someone with a key of the company, or at its login page, sends the form. That gives nothing by itself: who signs up
/// becomes a request that waits, apart from the people, for someone of the company. Only by a key, and where the company
/// turned it on, is who is on the HR list in at once; a direct link or door lets in whoever signs up.
/// </summary>
public sealed class RegisterSignup(
    ITenantContext tenantContext,
    SignupReceipts receipts,
    SignupLinkFinder finder,
    SignupRefusalCounter refusals,
    SignupScreening screening,
    SignupEnrollment enrollment) : IUseCase<RegisterSignupCommand, SignupReceipt>
{
    public async Task<Result<SignupReceipt>> HandleAsync(RegisterSignupCommand command, CancellationToken cancellationToken)
    {
        if (tenantContext.CurrentTenantId is not { IsEmpty: false } current) return Result<SignupReceipt>.Failure(SignupErrors.UnknownLink);
        var tenant = current;
        if (SignupKey.ReceiptHash(command.Receipt) is not { } receipt) return Result<SignupReceipt>.Failure(SignupErrors.ReceiptInvalid);
        // the answer of the first time did not arrive and the device sends again: it is the same person, whatever happened to the link since
        if (await receipts.ReceiptAsync(tenant, receipt, cancellationToken) is { } already) return Result<SignupReceipt>.Success(already);

        var found = await finder.FindAsync(command.Door, command.Key, cancellationToken);
        if (!found.IsSuccess) return Result<SignupReceipt>.Failure(found.Error);
        var link = found.Value;
        if (await refusals.HoldAsync(tenant, command.Address, link, cancellationToken) is { } held) return Result<SignupReceipt>.Failure(held);

        var screened = await screening.ScreenAsync(command, link, cancellationToken);
        if (!screened.IsSuccess) return Result<SignupReceipt>.Failure(screened.Error);
        return await enrollment.EnrollAsync(link, screened.Value, command.Password!, receipt, cancellationToken);
    }
}
