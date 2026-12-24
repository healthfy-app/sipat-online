using System.Net.Mail;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Domain.UnitTests.BuildingBlocks;

/// <summary>The one rule of what an e-mail is, which the record of a person, a purchase, a quote and a forgotten password go by.</summary>
public sealed class EmailAddressTests
{
    [Theory]
    [InlineData("ana@empresa.com")]
    [InlineData("ana.lima+sipat@rh.empresa.com.br")]
    [InlineData("joão@empresa.com")]
    [InlineData("\"ana,lima\"@empresa.com")]
    public void One_address_alone_is_an_e_mail(string text) => Assert.True(EmailAddress.IsOne(text));

    [Theory]
    [InlineData("")]
    [InlineData("ana")]
    [InlineData("ana@empresa")]
    [InlineData("ana@empresa.com.")]
    [InlineData("ana@empresa..com")]
    [InlineData("ana@@empresa.com")]
    [InlineData("ana,lima@empresa.com")]
    [InlineData("ana lima@empresa.com")]
    [InlineData("Ana <ana@empresa.com>")]
    [InlineData("<ana@empresa.com>")]
    [InlineData("ana@empresa.com,bia@empresa.com")]
    [InlineData("ana@empresa.com;bia@empresa.com")]
    public void Anything_else_is_none(string text) => Assert.False(EmailAddress.IsOne(text));

    [Theory]
    [InlineData("ana,lima@empresa.com", null)]
    [InlineData("ana lima@empresa.com", "lima@empresa.com")]
    [InlineData("Ana <ana@empresa.com>", "ana@empresa.com")]
    public void What_sends_the_e_mails_would_read_another_address_or_none(string text, string? read) =>
        Assert.Equal(read, MailAddress.TryCreate(text, out var address) ? address.Address : null);
}
