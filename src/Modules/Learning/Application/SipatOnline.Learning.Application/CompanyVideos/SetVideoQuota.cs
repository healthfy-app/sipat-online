using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Domain.Catalog;

namespace SipatOnline.Learning.Application.CompanyVideos;

/// <summary>The operation sets how much room a company has for its own videos. Answers the room it has from now on, in bytes.</summary>
public sealed class SetVideoQuota(ICompanyVideoAccounts accounts) : IUseCase<SetVideoQuotaCommand, long>
{
    public async Task<Result<long>> HandleAsync(SetVideoQuotaCommand command, CancellationToken cancellationToken)
    {
        if (command.Gigabytes is { } asked && !CompanyVideoQuota.CanBe(asked)) return CompanyVideoErrors.QuotaInvalid;
        long? bytes = command.Gigabytes is { } gigabytes ? CompanyVideoQuota.InBytes(gigabytes) : null;
        return await accounts.SetQuotaAsync(command.CompanyId, bytes, cancellationToken)
            ? Result<long>.Success(CompanyVideoQuota.For(bytes))
            : CompanyVideoErrors.CompanyNotFound;
    }
}
