using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Reach;
using SipatOnline.Learning.Domain.Catalog;

namespace SipatOnline.Learning.Application.CompanyVideos;

/// <summary>The operation sets how much room a company has for its own videos. Answers the room it has from now on, in bytes.</summary>
public sealed class SetVideoQuota(CompanyLearningAccess companies, ICompanyVideoAccounts accounts, AuditedChange changes, AuditLines lines)
    : IUseCase<SetVideoQuotaCommand, long>
{
    public async Task<Result<long>> HandleAsync(SetVideoQuotaCommand command, CancellationToken cancellationToken)
    {
        if (await companies.RefuseAsync(command.CompanyId, cancellationToken) is { } refused) return refused;
        if (command.Gigabytes is { } asked && !CompanyVideoQuota.CanBe(asked)) return CompanyVideoErrors.QuotaInvalid;

        long? bytes = command.Gigabytes is { } gigabytes ? CompanyVideoQuota.InBytes(gigabytes) : null;
        var set = await changes.RunAsync(
            async token => Result<bool>.Success(await accounts.SetQuotaAsync(command.CompanyId, bytes, token)),
            changed => changed
                ? [lines.In(new TenantId(command.CompanyId), "learning.company_videos.quota_changed", "tenant", command.CompanyId,
                    command.Gigabytes is { } room ? $"{room} GB" : "padrão")]
                : [],
            cancellationToken);
        return set.Map(_ => CompanyVideoQuota.For(bytes));
    }
}
