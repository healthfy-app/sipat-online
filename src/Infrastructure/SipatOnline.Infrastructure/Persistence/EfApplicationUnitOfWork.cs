using Microsoft.EntityFrameworkCore.Storage;
using SipatOnline.BuildingBlocks.Application;

namespace SipatOnline.Infrastructure.Persistence;

/// <summary>
/// The transaction of a use case. One opened while another is open joins it: its commit only saves, and the outer one
/// decides, so a use case made of others is all or nothing.
/// </summary>
public sealed class EfApplicationUnitOfWork(PlatformDbContext dbContext) : IApplicationUnitOfWork
{
    public async Task<IApplicationTransaction> BeginTransactionAsync(CancellationToken cancellationToken)
    {
        if (dbContext.Database.CurrentTransaction is not null) return new JoinedTransaction(dbContext);
        var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);
        return new EfApplicationTransaction(dbContext, transaction);
    }

    private sealed class EfApplicationTransaction(
        PlatformDbContext dbContext,
        IDbContextTransaction transaction) : IApplicationTransaction
    {
        private bool isCommitted;

        public async Task CommitAsync(CancellationToken cancellationToken)
        {
            await dbContext.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            isCommitted = true;
        }

        public async ValueTask DisposeAsync()
        {
            // one that ends without its commit is taken back here, and one whose connection fell does not fail again: what
            // broke it is what the caller hears, and the next transaction of the same request starts clean
            await transaction.DisposeAsync();
            // what was taken back is gone: nothing tracked may claim it was saved
            if (!isCommitted) dbContext.ChangeTracker.Clear();
        }
    }

    /// <summary>Inside the transaction already open: what it saves is kept or undone with the outer one.</summary>
    private sealed class JoinedTransaction(PlatformDbContext dbContext) : IApplicationTransaction
    {
        public Task CommitAsync(CancellationToken cancellationToken) => dbContext.SaveChangesAsync(cancellationToken);

        public ValueTask DisposeAsync() => ValueTask.CompletedTask;
    }
}
