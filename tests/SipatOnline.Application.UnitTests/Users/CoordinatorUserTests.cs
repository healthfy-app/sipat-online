using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Application.Users;

namespace SipatOnline.Application.UnitTests.Users;

/// <summary>
/// A coordinator reaches the collaborators of their units and nobody else.
/// </summary>
public sealed class CoordinatorUserTests : UserUseCaseScene
{
    [Fact]
    public async Task ACoordinatorTakesCareOfTheirUnitsCollaborators()
    {
        var (tenantId, unit, store) = (TenantId.New(), Guid.NewGuid(), new FakeUserAccountStore());
        var person = CreateUser(tenantId, "mat-1", "Ana Silva");
        store.AddExisting(person, unit);
        var service = CreateCoordinated(tenantId, store, unit);

        Assert.True((await service.RenameAsync(person.Id, "Ana Souza", CancellationToken.None)).IsSuccess);
        Assert.True((await service.ChangeActiveStatusAsync(person.Id, false, CancellationToken.None)).IsSuccess);
        Assert.False(store.IsActive(person));
    }

    [Fact]
    public async Task WhoIsOfAnotherUnitOrOfNoneDoesNotExistToACoordinator()
    {
        var (tenantId, unit, store) = (TenantId.New(), Guid.NewGuid(), new FakeUserAccountStore());
        var elsewhere = CreateUser(tenantId, "mat-1", "Ana Silva");
        var unplaced = CreateUser(tenantId, "mat-2", "Bruno Lima");
        store.AddExisting(elsewhere, Guid.NewGuid());
        store.AddExisting(unplaced);
        var service = CreateCoordinated(tenantId, store, unit);

        foreach (var person in new[] { elsewhere, unplaced })
        {
            Assert.Equal("user.not_found", (await service.RenameAsync(person.Id, "Outro Nome", CancellationToken.None)).Error.Code);
            Assert.Equal("user.not_found", (await service.ChangeActiveStatusAsync(person.Id, false, CancellationToken.None)).Error.Code);
            Assert.True(store.IsActive(person));
        }
    }

    [Fact]
    public async Task ACoordinatorOnlySeesTheOnesAboveThem()
    {
        var (tenantId, unit, store) = (TenantId.New(), Guid.NewGuid(), new FakeUserAccountStore());
        var admin = CreateUser(tenantId, "admin-1", "Ana Silva");
        var peer = CreateUser(tenantId, "mat-1", "Bruno Lima");
        store.AddAdministrator(admin, unit);
        store.AddCoordinator(peer, unit);
        var service = CreateCoordinated(tenantId, store, unit);

        foreach (var (person, code) in new[] { (admin, "identity.account.administrator"), (peer, "identity.account.coordinator") })
        {
            Assert.Equal(code, (await service.RenameAsync(person.Id, "Outro Nome", CancellationToken.None)).Error.Code);
            Assert.Equal(code, (await service.ChangeActiveStatusAsync(person.Id, false, CancellationToken.None)).Error.Code);
            Assert.True(store.IsActive(person));
        }
    }

    [Fact]
    public async Task ACoordinatorListsThePeopleOfTheirUnitsWhateverIsAsked()
    {
        var (tenantId, unit, store) = (TenantId.New(), Guid.NewGuid(), new FakeUserAccountStore());
        var service = CreateCoordinated(tenantId, store, unit);

        await service.ListParticipantsAsync(new ListParticipantsRequest(), CancellationToken.None);
        Assert.Equal([unit], store.LastScope!.Units!);
        await service.ListParticipantsAsync(new ListParticipantsRequest(UnitId: Guid.NewGuid()), CancellationToken.None);
        Assert.Empty(store.LastScope!.Units!);
    }

    private static UserUseCases CreateCoordinated(TenantId tenantId, FakeUserAccountStore store, Guid unit) =>
        CreateService(tenantId, PlatformRoles.Participant, store, reach: CompanyReach.Coordinator([unit]));
}
