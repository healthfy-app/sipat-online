using SipatOnline.Application.UnitTests.Tenancy.Fakes;
using SipatOnline.Tenancy.Application.Mail;

namespace SipatOnline.Application.UnitTests.Tenancy.Mail;

/// <summary>The e-mail of a forgotten password. One that asks for a password and gives a wrong reason for coming looks like a trap.</summary>
public sealed class PasswordResetLetterTests
{
    [Fact]
    public async Task Its_foot_says_that_a_new_password_was_asked_for()
    {
        var letter = await WriteAsync("Ana Lima");

        Assert.Equal("E-mail automático da SIPAT Online, enviado porque alguém pediu uma senha nova para o seu acesso ao portal da Aurora.", letter.Content.Why);
    }

    private static async Task<MailLetter> WriteAsync(string name) =>
        (await new PasswordResetLetter(new Tickets(name), new FakeMailDesk()).WriteAsync(Guid.NewGuid(), CancellationToken.None))!;

    private sealed class Tickets(string name) : IPasswordResetTickets
    {
        public Task<PasswordResetTicket?> IssueAsync(Guid userId, CancellationToken cancellationToken) =>
            Task.FromResult<PasswordResetTicket?>(new PasswordResetTicket("ana@aurora.test", name, "Aurora", "https://aurora.sipat.test/senha", 30));
    }
}
