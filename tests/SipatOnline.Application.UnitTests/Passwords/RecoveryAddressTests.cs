using SipatOnline.Infrastructure.Identity;

namespace SipatOnline.Application.UnitTests.Passwords;

public sealed class RecoveryAddressTests
{
    [Theory]
    [InlineData(" ana@aurora.com.br ", "Mat-001", "ana@aurora.com.br")]
    [InlineData(null, "gestora@aurora.com.br", "gestora@aurora.com.br")]
    [InlineData("", " gestora@aurora.com.br", "gestora@aurora.com.br")]
    [InlineData("ana@aurora.com.br", "outra@aurora.com.br", "ana@aurora.com.br")]
    public void The_e_mail_of_the_account_comes_first_then_a_login_that_is_one(string? email, string login, string expected) =>
        Assert.Equal(expected, RecoveryAddress.Of(email, login));

    [Theory]
    [InlineData(null, "Mat-001")]
    [InlineData(null, "123456")]
    [InlineData(null, "ana@servidor")]
    [InlineData(null, "Ana Souza <ana@aurora.com.br>")]
    [InlineData("não tem", "ana souza")]
    [InlineData(null, null)]
    public void A_matricula_or_a_name_is_no_address(string? email, string? login) => Assert.Null(RecoveryAddress.Of(email, login));
}
