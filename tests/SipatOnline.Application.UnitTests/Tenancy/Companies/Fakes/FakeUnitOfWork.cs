using SipatOnline.BuildingBlocks.Application;

namespace SipatOnline.Application.UnitTests.Tenancy.Companies.Fakes;

/// <summary>Notes "begin" and "commit" in the journal; a transaction that ends without its commit leaves no "commit".</summary>
internal sealed class FakeUnitOfWork(List<string> journal) : IApplicationUnitOfWork
{
    public Task<IApplicationTransaction> BeginTransactionAsync(CancellationToken cancellationToken)
    {
        journal.Add("begin");
        return Task.FromResult<IApplicationTransaction>(new Transaction(journal));
    }

    private sealed class Transaction(List<string> journal) : IApplicationTransaction
    {
        public Task CommitAsync(CancellationToken cancellationToken)
        {
            journal.Add("commit");
            return Task.CompletedTask;
        }

        public ValueTask DisposeAsync() => ValueTask.CompletedTask;
    }
}
