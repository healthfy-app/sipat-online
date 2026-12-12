namespace SipatOnline.Tenancy.Application.Payments;

/// <summary>Where the account is kept, sealed with a key that is not in the database. There is one, or none.</summary>
public interface IPaymentAccountStore
{
    /// <summary>Whether this server has the key that seals the account; without it none is kept nor read.</summary>
    bool CanKeep { get; }

    /// <summary>The account, or null when there is none or when it was sealed with another key.</summary>
    Task<PaymentAccount?> FindAsync(CancellationToken cancellationToken);

    /// <summary>Saved together with the audit record written before it, in the place of the one there was.</summary>
    Task SaveAsync(PaymentAccount account, CancellationToken cancellationToken);

    Task RemoveAsync(CancellationToken cancellationToken);
}
