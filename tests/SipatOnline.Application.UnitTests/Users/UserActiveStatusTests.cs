using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Application.UnitTests.Users;

/// <summary>
/// Who may inactivate and bring back whom, and that a company keeps an active administrator.
/// </summary>
public sealed class UserActiveStatusTests : UserUseCaseScene
{
    [Fact]
    public async Task ChangeActiveStatusAsync_AnAdministratorIsNotTouchedByAnother()
    {
        var tenantId = TenantId.New();
        var store = new FakeUserAccountStore();
        var other = CreateUser(tenantId, "admin-2", "Bruno Lima");
        store.AddAdministrator(other);
        store.AddAdministrator(CreateUser(tenantId, "admin-3", "Carla Dias"));
        var auditTrail = new FakeAuditTrail();
        var service = CreateService(tenantId, PlatformRoles.ClientAdmin, store, auditTrail: auditTrail);

        var result = await service.ChangeActiveStatusAsync(other.Id, false, CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Equal("identity.account.administrator", result.Error.Code);
        Assert.True(store.IsActive(other));
        Assert.Empty(auditTrail.Records);
    }

    [Fact]
    public async Task ChangeActiveStatusAsync_ACollaboratorIsInactivatedByTheAdministrator()
    {
        var tenantId = TenantId.New();
        var store = new FakeUserAccountStore();
        var person = CreateUser(tenantId, "mat-1", "Ana Silva");
        store.AddExisting(person);
        var service = CreateService(tenantId, PlatformRoles.ClientAdmin, store);

        var result = await service.ChangeActiveStatusAsync(person.Id, false, CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.False(store.IsActive(person));
    }

    [Fact]
    public async Task WhoComesBackReachesTheTrainingsAlreadyLiveOnce_AndANewNameDoesNot()
    {
        var (tenantId, store, arrival) = (TenantId.New(), new FakeUserAccountStore(), new FakeArrival());
        var person = CreateUser(tenantId, "mat-1", "Ana Silva", isActive: false);
        store.AddExisting(person);
        var service = CreateService(tenantId, PlatformRoles.ClientAdmin, store, arrival: arrival);

        var back = await service.ChangeActiveStatusAsync(person.Id, true, CancellationToken.None);

        Assert.True(back.Value.IsActive);
        Assert.Equal([person.Id], Assert.Single(arrival.Told));

        // already back, renamed, taken out: none of it is an arrival
        Assert.True((await service.ChangeActiveStatusAsync(person.Id, true, CancellationToken.None)).IsSuccess);
        Assert.True((await service.RenameAsync(person.Id, "Ana Souza", CancellationToken.None)).IsSuccess);
        Assert.True((await service.ChangeActiveStatusAsync(person.Id, false, CancellationToken.None)).IsSuccess);
        Assert.Single(arrival.Told);
    }

    [Fact]
    public async Task ChangeActiveStatusAsync_NobodyTakesTheirOwnAccessAway()
    {
        var tenantId = TenantId.New();
        var store = new FakeUserAccountStore();
        var me = CreateUser(tenantId, "admin-1", "Ana Silva");
        store.AddAdministrator(me);
        store.AddAdministrator(CreateUser(tenantId, "admin-2", "Bruno Lima"));
        var service = CreateService(tenantId, PlatformRoles.ClientAdmin, store, actorId: me.Id.Value.ToString("D"));

        var result = await service.ChangeActiveStatusAsync(me.Id, false, CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Equal("identity.self", result.Error.Code);
        Assert.True(store.IsActive(me));
    }

    [Fact]
    public async Task ChangeActiveStatusAsync_TheCompanyIsNeverLeftWithoutAnActiveAdministrator()
    {
        var tenantId = TenantId.New();
        var store = new FakeUserAccountStore();
        var last = CreateUser(tenantId, "admin-1", "Ana Silva");
        store.AddAdministrator(last);
        store.AddAdministrator(CreateUser(tenantId, "admin-2", "Bruno Lima", isActive: false));
        store.AddExisting(CreateUser(tenantId, "mat-1", "Carla Dias"));
        var service = CreateService(tenantId, PlatformRoles.PlatformOperator, store);

        var result = await service.ChangeActiveStatusAsync(last.Id, false, CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Equal("identity.admin.last", result.Error.Code);
        Assert.True(store.IsActive(last));
    }

    [Fact]
    public async Task ChangeActiveStatusAsync_TheOperationInactivatesAnAdministratorWhenAnotherStays()
    {
        var tenantId = TenantId.New();
        var store = new FakeUserAccountStore();
        var leaving = CreateUser(tenantId, "admin-1", "Ana Silva");
        store.AddAdministrator(leaving);
        store.AddAdministrator(CreateUser(tenantId, "admin-2", "Bruno Lima"));
        var service = CreateService(tenantId, PlatformRoles.PlatformOperator, store);

        var result = await service.ChangeActiveStatusAsync(leaving.Id, false, CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.False(store.IsActive(leaving));
    }
}
