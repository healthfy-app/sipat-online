using SipatOnline.Tenancy.Domain.Contacts;

namespace SipatOnline.Application.UnitTests.Tenancy.Contacts;

public sealed class ContactRulesTests
{
    [Theory]
    [InlineData("(11) 93226-4036", "11932264036")]
    [InlineData("11 3222-4036", "1132224036")]
    [InlineData("93226-4036", null)]
    [InlineData(null, null)]
    public void A_phone_needs_its_area_code(string? typed, string? kept) => Assert.Equal(kept, ContactRules.Phone(typed));

    [Theory]
    [InlineData("  Ana@Empresa.COM ", "ana@empresa.com")]
    [InlineData("Ana <ana@empresa.com>", null)]
    [InlineData("ana@empresa", null)]
    [InlineData("ana prado@empresa.com", null)]
    [InlineData(" ", null)]
    [InlineData(null, null)]
    public void An_email_is_one_address_in_small_letters(string? typed, string? kept) => Assert.Equal(kept, ContactRules.Email(typed));

    [Fact]
    public void A_name_is_trimmed_and_fits_its_column()
    {
        Assert.Equal("Ana Prado", ContactRules.Name("  Ana Prado "));
        Assert.Equal(ContactRules.NameLength, ContactRules.Name(new string('a', ContactRules.NameLength))?.Length);
        Assert.Null(ContactRules.Name(new string('a', ContactRules.NameLength + 1)));
        Assert.Null(ContactRules.Name("  "));
    }
}
