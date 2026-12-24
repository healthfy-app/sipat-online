using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Application;
using SipatOnline.Identity.Application.Credentials;
using SipatOnline.Identity.Application.Users;

namespace SipatOnline.Application.UnitTests.Users;

/// <summary>
/// Changing the login and the password of an account, and the sessions a new password ends.
/// </summary>
public sealed class CredentialChangeTests : CompanyAccountScene
{
    [Fact]
    public async Task The_same_login_again_changes_nothing()
    {
        var world = new World(CompanyReach.Administrator);
        var person = world.Add(CompanyLevel.Collaborator, login: "Mat-001");

        var result = await world.ChangeLogin.HandleAsync(new ChangeEmployeeLoginCommand(person, "mat-001"), CancellationToken.None);

        Assert.Equal("Mat-001", result.Value);
        Assert.Empty(world.Credentials.Logins);
        Assert.Empty(world.Audit);
    }

    [Fact]
    public async Task A_login_another_account_has_is_a_conflict()
    {
        var world = new World(CompanyReach.Administrator);
        var person = world.Add(CompanyLevel.Collaborator, login: "Mat-001");
        world.Credentials.Taken = true;

        var result = await world.ChangeLogin.HandleAsync(new ChangeEmployeeLoginCommand(person, "Mat-002"), CancellationToken.None);

        Assert.Equal("identity.login_identifier.duplicate", result.Error.Code);
        Assert.Equal(ErrorKind.Conflict, result.Error.Kind);
        Assert.Empty(world.Audit);
        Assert.False(world.Committed);
    }

    [Fact]
    public async Task A_new_password_ends_the_old_sessions()
    {
        var world = new World(CompanyReach.Administrator);
        var person = world.Add(CompanyLevel.Collaborator);

        var result = await world.ResetPassword.HandleAsync(new ResetEmployeePasswordCommand(person, "Nova-Senha-1"), CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal([person], world.Credentials.Unlocked);
        Assert.Equal(UserAuditActions.PasswordReset, Assert.Single(world.Audit).Action);
        Assert.True(world.Committed);
    }

    [Fact]
    public async Task A_new_password_is_not_kept_when_the_old_sessions_could_not_be_ended()
    {
        var world = new World(CompanyReach.Administrator);
        var person = world.Add(CompanyLevel.Collaborator);
        world.Credentials.SessionsRefusal = IdentityErrors.UpdateFailed;

        var result = await world.ResetPassword.HandleAsync(new ResetEmployeePasswordCommand(person, "Nova-Senha-1"), CancellationToken.None);

        Assert.Equal(IdentityErrors.UpdateFailed, result.Error);
        Assert.Empty(world.Audit);
        Assert.False(world.Committed);
    }

    [Fact]
    public async Task An_administrator_does_not_change_the_login_of_another()
    {
        var world = new World(CompanyReach.Administrator);
        var other = world.Add(CompanyLevel.Administrator);

        var result = await world.ChangeLogin.HandleAsync(new ChangeEmployeeLoginCommand(other, "Mat-009"), CancellationToken.None);

        Assert.Equal("identity.account.administrator", result.Error.Code);
        Assert.Equal(ErrorKind.Forbidden, result.Error.Kind);
        Assert.Empty(world.Credentials.Logins);
    }
}
