using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Application;
using SipatOnline.Identity.Application.Sessions;
using SipatOnline.Identity.Application.Users;

namespace SipatOnline.Application.UnitTests.Sessions;

/// <summary>
/// Signing in to a company: the password, the tries of a login and what a failure says.
/// </summary>
public sealed class CompanySignInTests : SessionScene
{
    [Fact]
    public async Task SignIn_opens_the_session_with_the_password_of_the_company_s_account()
    {
        var world = new World { PasswordOpens = true };

        var result = await CompanySignIn(world).HandleAsync(new SignInCommand(Host, "Mat-001", "senha"), CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal((Host, "Mat-001"), world.Throttled);
        Assert.Equal((Company, "Mat-001", "senha"), world.SignedInWith);
        Assert.False(world.AskedWaiting);
    }

    [Fact]
    public async Task SignIn_stops_before_the_password_when_the_login_used_its_tries()
    {
        var world = new World { TriesLeft = false, PasswordOpens = true, Waiting = true };

        var result = await CompanySignIn(world).HandleAsync(new SignInCommand(Host, "Mat-001", "senha"), CancellationToken.None);

        Assert.Equal(IdentityErrors.TooManySignIns, result.Error);
        Assert.Equal(ErrorKind.TooManyRequests, result.Error.Kind);
        Assert.Null(world.SignedInWith);
        Assert.False(world.AskedWaiting);
    }

    [Fact]
    public async Task SignIn_that_fails_only_says_that_it_failed()
    {
        var world = new World();

        var result = await CompanySignIn(world).HandleAsync(new SignInCommand(Host, "Mat-001", "errada"), CancellationToken.None);

        Assert.Equal(IdentityErrors.SignInRefused, result.Error);
        Assert.Equal(ErrorKind.Unauthorized, result.Error.Kind);
        Assert.True(world.AskedWaiting);
    }

    [Fact]
    public async Task SignIn_tells_a_waiting_signup_only_after_the_password_did_not_open()
    {
        var world = new World { Waiting = true };

        var result = await CompanySignIn(world).HandleAsync(new SignInCommand(Host, "Mat-001", "senha"), CancellationToken.None);

        Assert.Equal(IdentityErrors.SignupWaiting, result.Error);
        Assert.Equal(ErrorKind.Forbidden, result.Error.Kind);
        Assert.NotNull(world.SignedInWith);
    }

    [Theory]
    [InlineData(false, "Mat-001", "senha")]
    [InlineData(true, " ", "senha")]
    [InlineData(true, null, "senha")]
    [InlineData(true, "Mat-001", "")]
    [InlineData(true, "Mat-001", null)]
    public async Task SignIn_without_a_company_or_a_field_never_tries_the_password(bool inCompany, string? login, string? password)
    {
        var world = new World { RequestCompany = inCompany ? Company : null, PasswordOpens = true };

        var result = await CompanySignIn(world).HandleAsync(new SignInCommand(Host, login, password), CancellationToken.None);

        Assert.Equal(IdentityErrors.SignInRefused, result.Error);
        Assert.Null(world.SignedInWith);
    }

    private static SignIn CompanySignIn(World world) => new(new UserAccess(world, world, world), world, world, world);
}
