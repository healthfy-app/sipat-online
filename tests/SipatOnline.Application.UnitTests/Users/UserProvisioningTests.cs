using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Application.Users;

namespace SipatOnline.Application.UnitTests.Users;

/// <summary>
/// Who may create an account, in which company, what is told when something is missing and what the new person
/// receives.
/// </summary>
public sealed class UserProvisioningTests : UserUseCaseScene
{
    [Fact]
    public async Task ProvisionAsync_WithClientAdminAndParticipant_CreatesInCurrentTenant()
    {
        var tenantId = TenantId.New();
        var store = new FakeUserAccountStore();
        var auditTrail = new FakeAuditTrail();
        var service = CreateService(tenantId, PlatformRoles.ClientAdmin, store, auditTrail: auditTrail);

        var result = await service.ProvisionAsync(
            new ProvisionUserRequest("Mat-001", "Ana Silva", "not-logged", PlatformRoles.Participant),
            CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(tenantId, result.Value.TenantId);
        Assert.Equal("MAT-001", result.Value.LoginIdentifier.NormalizedValue);
        Assert.Equal("not-logged", store.LastInitialPassword);
        Assert.Equal(PlatformRoles.Participant, store.LastRole);
        Assert.Equal("identity.user.provisioned", Assert.Single(auditTrail.Records).Action);
    }

    [Fact]
    public async Task A_new_account_reaches_the_trainings_already_live_and_a_refused_one_does_not()
    {
        var tenantId = TenantId.New();
        var arrival = new FakeArrival();
        var service = CreateService(tenantId, PlatformRoles.ClientAdmin, new FakeUserAccountStore(), arrival: arrival);

        var created = await service.ProvisionAsync(
            new ProvisionUserRequest("Mat-001", "Ana Silva", "password", PlatformRoles.Participant),
            CancellationToken.None);
        var refused = await service.ProvisionAsync(
            new ProvisionUserRequest("Mat-002", "Bia Lima", "password", PlatformRoles.ClientAdmin),
            CancellationToken.None);

        Assert.Equal([created.Value.Id], Assert.Single(arrival.Told));
        Assert.Equal("identity.role.assignment_forbidden", refused.Error.Code);
        Assert.Equal(ErrorKind.Forbidden, refused.Error.Kind);
    }

    [Fact]
    public async Task ProvisionAsync_WithoutTenantContext_FailsBeforeAccessingStore()
    {
        var store = new FakeUserAccountStore();
        var service = CreateService(null, PlatformRoles.ClientAdmin, store);

        var result = await service.ProvisionAsync(
            new ProvisionUserRequest("Mat-001", "Ana Silva", "password", PlatformRoles.Participant),
            CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Equal("tenant.context.required", result.Error.Code);
        Assert.Null(store.LastCreatedUser);
    }

    [Fact]
    public async Task ProvisionAsync_ClientAdminCannotGrantAdministrativeRole()
    {
        var store = new FakeUserAccountStore();
        var service = CreateService(TenantId.New(), PlatformRoles.ClientAdmin, store);

        var result = await service.ProvisionAsync(
            new ProvisionUserRequest("Mat-001", "Ana Silva", "password", PlatformRoles.ClientAdmin),
            CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Equal("identity.role.assignment_forbidden", result.Error.Code);
        Assert.Null(store.LastCreatedUser);
    }

    [Fact]
    public async Task ProvisionAsync_UnauthorizedActorCannotCreateAccount()
    {
        var store = new FakeUserAccountStore();
        var service = CreateService(TenantId.New(), PlatformRoles.Participant, store);

        var result = await service.ProvisionAsync(
            new ProvisionUserRequest("Mat-001", "Ana Silva", "password", PlatformRoles.Participant),
            CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Equal("identity.users.create_forbidden", result.Error.Code);
        Assert.Null(store.LastCreatedUser);
    }

    [Theory]
    [InlineData("", "Ana Silva", "password", PlatformRoles.Participant, "O login é obrigatório.")]
    [InlineData("Mat-001", " ", "password", PlatformRoles.Participant, "O nome de exibição é obrigatório.")]
    [InlineData("Mat-001", "Ana Silva", " ", PlatformRoles.Participant, "Informe a senha inicial.")]
    [InlineData("Mat-001", "Ana Silva", "password", "Diretor", "O perfil informado não é válido.")]
    public async Task ProvisionAsync_WhatIsMissingIsToldInPortugueseBeforeTheStore(
        string login, string name, string password, string role, string message)
    {
        var store = new FakeUserAccountStore();
        var service = CreateService(TenantId.New(), PlatformRoles.ClientAdmin, store);

        var result = await service.ProvisionAsync(new ProvisionUserRequest(login, name, password, role), CancellationToken.None);

        Assert.Equal(message, result.Error.Message);
        Assert.Null(store.LastCreatedUser);
    }
}
