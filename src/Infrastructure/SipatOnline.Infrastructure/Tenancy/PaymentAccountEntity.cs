namespace SipatOnline.Infrastructure.Tenancy;

/// <summary>The account that charges for the site, sealed whole. It is the platform's own: no company reads it, and there is one at most.</summary>
public sealed class PaymentAccountEntity
{
    public const int OnlyId = 1;

    public const int SealLength = 4_000;

    public int Id { get; set; }

    /// <summary>The credentials, under a key that is not in the database.</summary>
    public string Seal { get; set; } = string.Empty;

    public DateTimeOffset ConnectedAt { get; set; }

    /// <summary>The last notice of the gateway, its last answer, the last charge it made and the last it did not, and its last failure with the reason (PaymentFailure).</summary>
    public DateTimeOffset? NoticeAt { get; set; }

    public DateTimeOffset? AnsweredAt { get; set; }

    public DateTimeOffset? ChargedAt { get; set; }

    public DateTimeOffset? ChargeFailedAt { get; set; }

    public DateTimeOffset? FailedAt { get; set; }

    public int? Failure { get; set; }
}
