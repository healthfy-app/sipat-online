namespace SipatOnline.Tenancy.Application.Mail;

/// <summary>
/// To who forgot the password and has an e-mail on the account: the link to choose a new one. It never carries a password,
/// and says what to do if the person did not ask for it.
/// </summary>
public sealed class PasswordResetLetter(IPasswordResetTickets tickets, ISiteMailDesk desk) : ISiteMailWriter
{
    public SiteMailKind Kind => SiteMailKind.PasswordReset;

    public async Task<MailLetter?> WriteAsync(Guid reference, CancellationToken cancellationToken)
    {
        if (await tickets.IssueAsync(reference, cancellationToken) is not { } ticket) return null;
        var first = ticket.Name.Split(' ', StringSplitOptions.RemoveEmptyEntries).FirstOrDefault();
        var content = new MailContent(
            $"O link para criar uma senha nova no portal da {ticket.Company}. Vale por {ticket.Minutes} minutos.",
            "Senha nova",
            "Crie uma senha nova",
            $"para o portal da {ticket.Company}.",
            [
                first is null ? "Olá," : $"Olá, {first}.",
                $"Recebemos um pedido de senha nova para o seu acesso ao portal da {ticket.Company}. É só abrir o link abaixo e escolher a senha.",
            ])
        {
            Action = new MailAction("Criar senha nova", ticket.Link, $"O link vale por {ticket.Minutes} minutos e só funciona uma vez."),
            Closing =
            [
                "Não foi você que pediu? Pode ignorar este e-mail: a sua senha continua a mesma.",
            ],
            Why = $"E-mail automático da SIPAT Online, enviado porque alguém pediu uma senha nova para o seu acesso ao portal da {ticket.Company}.",
        };
        return new MailLetter(ticket.Email, desk.Answers, null, $"Senha nova para o portal da {ticket.Company}", content);
    }
}
