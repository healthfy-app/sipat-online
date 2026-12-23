namespace SipatOnline.Tenancy.Application.Finance;

/// <summary>Where the sales written by hand are kept.</summary>
public interface IDirectSaleStore
{
    Task<IReadOnlyList<DirectSale>> AllAsync(CancellationToken cancellationToken);

    Task<DirectSale?> FindAsync(Guid id, CancellationToken cancellationToken);

    Task AddAsync(DirectSale sale, CancellationToken cancellationToken);

    Task SaveAsync(DirectSale sale, CancellationToken cancellationToken);

    Task RemoveAsync(Guid id, CancellationToken cancellationToken);
}
