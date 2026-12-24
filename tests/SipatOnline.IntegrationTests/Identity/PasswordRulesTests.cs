using Microsoft.Extensions.DependencyInjection;
using SipatOnline.Identity.Application.Passwords;
using SipatOnline.Identity.Domain.Users;
using SipatOnline.IntegrationTests.Support;

namespace SipatOnline.IntegrationTests.Identity;

/// <summary>What ASP.NET Identity weighs before it keeps a password is the rule of the domain. Needs no database.</summary>
public sealed class PasswordRulesTests
{
    [Fact]
    public async Task A_password_is_taken_up_to_the_length_the_domain_says()
    {
        await using var factory = new SipatOnlineApiFactory();
        await using var scope = factory.Services.CreateAsyncScope();
        var rules = scope.ServiceProvider.GetRequiredService<IPasswordRules>();

        Assert.False(await rules.AcceptsAsync(new string('x', PasswordLength.Minimum - 1)));
        Assert.True(await rules.AcceptsAsync(new string('x', PasswordLength.Maximum)));
        Assert.False(await rules.AcceptsAsync(new string('x', PasswordLength.Maximum + 1)));
    }
}
