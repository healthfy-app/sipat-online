using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Identity.Application.Registry;

public sealed class SaveProfileRules(RegistryAccess access, IProfileRulesStore rules, IRegistryStore store, RegistryHistory history) : IUseCase<SaveProfileRulesCommand, ProfileRules>
{
    public async Task<Result<ProfileRules>> HandleAsync(SaveProfileRulesCommand command, CancellationToken cancellationToken)
    {
        var caller = await access.CompanyAsync(cancellationToken);
        if (!caller.IsSuccess) return Result<ProfileRules>.Failure(caller.Error);
        if (await rules.PutAsync(caller.Value.Tenant, command.Rules, cancellationToken))
        {
            await history.WriteAsync("identity.registry.rules_changed", null, caller.Value.Tenant.ToString("D"), cancellationToken);
            await store.SaveAsync(cancellationToken);
        }

        return Result<ProfileRules>.Success(command.Rules);
    }
}
