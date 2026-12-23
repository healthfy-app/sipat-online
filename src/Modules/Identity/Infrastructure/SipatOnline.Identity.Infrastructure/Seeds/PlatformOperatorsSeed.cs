using Microsoft.Extensions.Options;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.Infrastructure.Persistence;

namespace SipatOnline.Identity.Infrastructure.Seeds;

/// <summary>The owners of the platform, one after the other.</summary>
public sealed class PlatformOperatorsSeed(SeededAccounts accounts, IOptions<PlatformOperatorOptions> settings) : IDatabaseSeed
{
    public async Task SeedAsync(CancellationToken cancellationToken)
    {
        var owners = settings.Value;
        await EnsureAsync(owners.LoginIdentifier, owners.DisplayName, owners.Password, cancellationToken);
        foreach (var owner in owners.Additional) await EnsureAsync(owner.LoginIdentifier, owner.DisplayName, owner.Password, cancellationToken);
    }

    private Task EnsureAsync(string? login, string? name, string? password, CancellationToken cancellationToken) =>
        string.IsNullOrEmpty(password)
            ? Task.CompletedTask
            : accounts.EnsureAsync(
                new SeededAccount(
                    "platform operator",
                    CompanyId: null,
                    string.IsNullOrWhiteSpace(login) ? PlatformOperatorOptions.DefaultLogin : login,
                    string.IsNullOrWhiteSpace(name) ? PlatformOperatorOptions.DefaultName : name,
                    password,
                    PlatformRoles.PlatformOperator),
                cancellationToken);
}
