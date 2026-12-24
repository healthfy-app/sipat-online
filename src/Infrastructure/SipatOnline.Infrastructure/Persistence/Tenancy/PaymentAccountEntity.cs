namespace SipatOnline.Infrastructure.Persistence.Tenancy;

/// <summary>The account that charges for the site, sealed whole. It is the platform's own: no company reads it.</summary>
public sealed class PaymentAccountEntity
{
    /// <summary>The account at Asaas. The rows 1 and 2 are of the gateway there was before (PicPay), and nobody reads them.</summary>
    public const int AsaasId = 3;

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
