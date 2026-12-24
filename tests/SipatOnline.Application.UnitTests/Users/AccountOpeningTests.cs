using SipatOnline.Application.UnitTests.Platform;
using SipatOnline.Application.UnitTests.Tenancy.Fakes;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Application;
using SipatOnline.Identity.Application.Accounts;
using SipatOnline.Identity.Application.Users;

namespace SipatOnline.Application.UnitTests.Users;

/// <summary>The account made together with what it takes care of: the administrator of a new company, or a partner's manager.</summary>
public sealed class AccountOpeningTests
{
    private static readonly TenantId Company = TenantId.New();
    private readonly PlatformDirectoryWorld world = new();
    private readonly FakeNewAccounts accounts = new();

    [Theory]
    [InlineData(PlatformRoles.ClientAdmin, UserAuditActions.LevelGiven)]
    [InlineData(PlatformRoles.PartnerManager, UserAuditActions.PartnerManagementGiven)]
    public async Task The_history_of_the_company_starts_with_who_was_given_it(string role, string given)
    {
        var opened = await Opening().OpenAsync(Company, "admin", "Ana Silva", "a senha", role, CancellationToken.None);

        var record = Assert.Single(world.Audit);
        Assert.Equal(given, record.Action);
        Assert.Equal(Company, record.TenantId);
        Assert.Equal(opened.Value.ToString("D"), record.SubjectId);
    }

    [Fact]
    public async Task Without_a_password_nothing_is_opened()
    {
        var opened = await Opening().OpenAsync(Company, "admin", "Ana Silva", "", PlatformRoles.ClientAdmin, CancellationToken.None);

        Assert.Equal(IdentityErrors.OpeningIncomplete, opened.Error);
        Assert.Null(accounts.Password);
        Assert.Empty(world.Audit);
    }

    private AccountOpening Opening()
    {
        var clock = new FixedClock(DateTimeOffset.UnixEpoch.AddYears(57));
        return new AccountOpening(new AccountProvisioning(
            accounts, world.Arrival, new AuditedChange(world, world), new AuditLines(world, world, clock), clock));
    }
}
