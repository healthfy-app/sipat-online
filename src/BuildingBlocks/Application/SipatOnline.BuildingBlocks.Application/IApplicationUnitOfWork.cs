namespace SipatOnline.BuildingBlocks.Application;

public interface IApplicationUnitOfWork
{
    Task<IApplicationTransaction> BeginTransactionAsync(CancellationToken cancellationToken);
}
