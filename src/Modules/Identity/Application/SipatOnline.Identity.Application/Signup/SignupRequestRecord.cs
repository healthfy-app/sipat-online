using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Domain.Signup;

namespace SipatOnline.Identity.Application.Signup;

/// <summary>
/// The request a form leaves: let in (<c>UserId</c>, nothing else of the person, who is in the company now) or waiting
/// (<c>Waiting</c>, all that the account will be made of).
/// </summary>
public sealed record SignupRequestRecord(Guid Id, TenantId TenantId, Guid LinkId, string LinkName, SignupStatus Status, string ReceiptHash,
    DateTimeOffset CreatedAt, DateTimeOffset? DecidedAt, Guid? UserId, SignupWaitingData? Waiting);
