using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Catalog;
using SipatOnline.Learning.Domain.Catalog;

namespace SipatOnline.Learning.Application.CompanyVideos;

/// <summary>The operation sets how much room a company has for its own videos. Answers the room it has from now on, in bytes.</summary>
public sealed class SetVideoQuota(CatalogAccess access, ICompanyVideoAccounts accounts, AuditedChange changes, AuditLines lines)
    : IUseCase<SetVideoQuotaCommand, long>
{
    public async Task<Result<long>> HandleAsync(SetVideoQuotaCommand command, CancellationToken cancellationToken)
    {
        var permission = access.Operation();
        if (!permission.IsSuccess) return permission.Error;
        if (command.Gigabytes is { } asked && !CompanyVideoQuota.CanBe(asked)) return CompanyVideoErrors.QuotaInvalid;

        long? bytes = command.Gigabytes is { } gigabytes ? CompanyVideoQuota.InBytes(gigabytes) : null;
        return await changes.RunAsync(
            async token => await accounts.SetQuotaAsync(command.CompanyId, bytes, token)
                ? Result<long>.Success(CompanyVideoQuota.For(bytes))
                : CompanyVideoErrors.CompanyNotFound,
            _ => lines.In(new TenantId(command.CompanyId), "learning.company_videos.quota_changed", "tenant", command.CompanyId,
                command.Gigabytes is { } room ? $"{room} GB" : "padrão"),
            cancellationToken);
    }
}
