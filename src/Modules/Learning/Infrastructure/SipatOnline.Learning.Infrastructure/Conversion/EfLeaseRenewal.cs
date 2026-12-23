using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Application.Plans;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Infrastructure;
using SipatOnline.Infrastructure.Learning;
using SipatOnline.Infrastructure.Tenancy;
using SipatOnline.Learning.Application.Catalog;
using SipatOnline.Learning.Domain.Catalog;
using SipatOnline.Learning.Domain.Games;
using SipatOnline.Learning.Domain.Programs;

namespace SipatOnline.Learning.Infrastructure.Conversion;

/// <summary>Pushes <c>LeaseUntil</c> forward from its own DI scope: the DbContext of the conversion is busy and not thread-safe.</summary>
public sealed class EfLeaseRenewal(IServiceScopeFactory scopes, VideoConversionInstance instance) : ILeaseRenewal
{
    public async Task<bool> RenewAsync(Guid jobId, DateTimeOffset until, CancellationToken cancellationToken)
    {
        var me = instance.Id;
        await using var scope = scopes.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<PlatformDbContext>().VideoConversionJobs
            .Where(job => job.Id == jobId && job.Status == VideoConversionJobEntity.Running && job.LeasedBy == me)
            .ExecuteUpdateAsync(setters => setters.SetProperty(job => job.LeaseUntil, until), cancellationToken) > 0;
    }
}
