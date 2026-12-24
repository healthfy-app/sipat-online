using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Application.Users;

namespace SipatOnline.Application.UnitTests.Users;

/// <summary>
/// Correcting a name, and who is given the list of people and how much of it.
/// </summary>
public sealed class UserRenameAndListTests : UserUseCaseScene
{
    [Fact]
    public async Task RenameAsync_UserFromDifferentTenantIsNotFound()
    {
        var store = new FakeUserAccountStore();
        var user = CreateUser(TenantId.New(), "Mat-001", "Ana Silva");
        store.AddExisting(user);
        var service = CreateService(TenantId.New(), PlatformRoles.ClientAdmin, store);

        var result = await service.RenameAsync(user.Id, "Maria Souza", CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Equal("user.not_found", result.Error.Code);
        Assert.Equal("Ana Silva", user.DisplayName.Value);
    }

    [Fact]
    public async Task RenameAsync_AnAdministratorCorrectsTheRecordOfAnother()
    {
        var tenantId = TenantId.New();
        var store = new FakeUserAccountStore();
        var other = CreateUser(tenantId, "admin-2", "Bruno Lima");
        store.AddAdministrator(other);
        var service = CreateService(tenantId, PlatformRoles.ClientAdmin, store);

        var result = await service.RenameAsync(other.Id, "Bruno Lima Neto", CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal("Bruno Lima Neto", other.DisplayName.Value);
    }

    [Fact]
    public async Task RenameAsync_AnAdministratorCorrectsTheirOwnName()
    {
        var tenantId = TenantId.New();
        var store = new FakeUserAccountStore();
        var me = CreateUser(tenantId, "admin-1", "Ana Silva");
        store.AddAdministrator(me);
        var service = CreateService(tenantId, PlatformRoles.ClientAdmin, store, actorId: me.Id.Value.ToString("D"));

        var result = await service.RenameAsync(me.Id, "Ana Souza", CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal("Ana Souza", me.DisplayName.Value);
    }

    [Fact]
    public async Task WhoManagesNobodyIsNotGivenTheList()
    {
        var service = CreateService(TenantId.New(), PlatformRoles.Participant, new FakeUserAccountStore());

        var result = await service.ListParticipantsAsync(new ListParticipantsRequest(), CancellationToken.None);

        Assert.Equal("identity.participants.forbidden", result.Error.Code);
    }

    [Fact]
    public async Task APageLargerThanTheListGivesIsRefused()
    {
        var service = CreateService(TenantId.New(), PlatformRoles.ClientAdmin, new FakeUserAccountStore());

        var result = await service.ListParticipantsAsync(
            new ListParticipantsRequest(Limit: ListParticipants.MaximumLimit + 1), CancellationToken.None);

        Assert.Equal("identity.invalid_page", result.Error.Code);
    }
}
