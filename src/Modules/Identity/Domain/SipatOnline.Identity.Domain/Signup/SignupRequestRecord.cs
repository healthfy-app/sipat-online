using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Domain.Signup.Links;
using SipatOnline.Identity.Domain.Users;

namespace SipatOnline.Identity.Domain.Signup;

/// <summary>
/// The request a form leaves: let in (<c>UserId</c>, nothing else of the person, who is in the company now) or waiting
/// (<c>Waiting</c>, all that the account will be made of).
/// </summary>
public sealed record SignupRequestRecord(Guid Id, TenantId TenantId, Guid LinkId, string LinkName, SignupStatus Status, string ReceiptHash,
    DateTimeOffset CreatedAt, DateTimeOffset? DecidedAt, Guid? UserId, SignupWaitingData? Waiting)
{
    /// <summary>A new request, of who waits for someone to look.</summary>
    public static SignupRequestRecord Waits(SignupLinkRecord link, string receiptHash, DateTimeOffset now, SignupWaitingData person) =>
        new(Guid.NewGuid(), link.TenantId, link.Id, link.Name, SignupStatus.Pending, receiptHash, now, null, null, person);

    /// <summary>A new request, of who is let in with it.</summary>
    public static SignupRequestRecord Enters(SignupLinkRecord link, string receiptHash, DateTimeOffset now, UserId account) =>
        new(Guid.NewGuid(), link.TenantId, link.Id, link.Name, SignupStatus.Approved, receiptHash, now, now, account.Value, null);
}
