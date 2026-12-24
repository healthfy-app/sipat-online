using SipatOnline.Identity.Application;
using SipatOnline.Identity.Application.Sessions;

namespace SipatOnline.Application.UnitTests.Sessions;

/// <summary>
/// Signing in to the operation, with the password of the operation and the same tries as any login.
/// </summary>
public sealed class OperatorSignInTests : SessionScene
{
    [Fact]
    public async Task An_operator_signs_in_with_the_password_of_the_operation()
    {
        var world = new World { RequestCompany = null, PasswordOpens = true };

        var result = await new SignInOperator(world, world)
            .HandleAsync(new SignInOperatorCommand(Host, "platform-operator", "senha"), CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal((Host, "platform-operator"), world.Throttled);
        Assert.Equal(("platform-operator", "senha"), world.OperatorSignedInWith);
    }

    [Fact]
    public async Task An_operator_has_the_same_tries_a_minute_as_any_login()
    {
        var world = new World { RequestCompany = null, TriesLeft = false, PasswordOpens = true };

        var result = await new SignInOperator(world, world)
            .HandleAsync(new SignInOperatorCommand(Host, "platform-operator", "senha"), CancellationToken.None);

        Assert.Equal(IdentityErrors.TooManySignIns, result.Error);
        Assert.Null(world.OperatorSignedInWith);
    }

    [Fact]
    public async Task An_operator_sign_in_that_fails_only_says_that_it_failed()
    {
        var world = new World { RequestCompany = null };

        var result = await new SignInOperator(world, world)
            .HandleAsync(new SignInOperatorCommand(Host, "platform-operator", "errada"), CancellationToken.None);

        Assert.Equal(IdentityErrors.SignInRefused, result.Error);
        Assert.NotNull(world.OperatorSignedInWith);
    }

    [Theory]
    [InlineData(" ", "senha")]
    [InlineData(null, "senha")]
    [InlineData("platform-operator", "")]
    [InlineData("platform-operator", null)]
    public async Task An_operator_sign_in_without_a_field_never_tries_the_password(string? login, string? password)
    {
        var world = new World { RequestCompany = null, PasswordOpens = true };

        var result = await new SignInOperator(world, world)
            .HandleAsync(new SignInOperatorCommand(Host, login, password), CancellationToken.None);

        Assert.Equal(IdentityErrors.SignInRefused, result.Error);
        Assert.Null(world.OperatorSignedInWith);
    }
}
