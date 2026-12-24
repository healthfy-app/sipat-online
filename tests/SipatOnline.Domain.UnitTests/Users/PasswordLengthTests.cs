using SipatOnline.Identity.Domain.Users;

namespace SipatOnline.Domain.UnitTests.Users;

/// <summary>The one rule of every password someone chooses.</summary>
public sealed class PasswordLengthTests
{
    [Theory]
    [InlineData(5, false)]
    [InlineData(6, true)]
    [InlineData(128, true)]
    [InlineData(129, false)]
    public void A_password_has_from_6_to_128_characters(int length, bool fits) => Assert.Equal(fits, PasswordLength.Fits(new string('x', length)));
}
