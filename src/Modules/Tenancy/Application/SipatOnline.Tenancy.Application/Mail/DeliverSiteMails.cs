using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Tenancy.Application.Mail;

/// <summary>
/// One round of the e-mails that are due. Each one is taken, written from what it is about now, handed to the mail server
/// and marked. One that fails waits longer after each try and is given up after the last; one that waited too long says
/// something that is no longer news and is dropped. Whatever happens to one, the others still leave.
/// </summary>
public sealed class DeliverSiteMails(ISiteMailOutbox outbox, IEnumerable<ISiteMailWriter> writers, ISiteMailPost post, TimeProvider clock)
    : IUseCase<DeliverSiteMailsCommand, SiteMailRound>
{
    private const string Stale = "esperou demais: o que dizia não é mais novidade";
    private const string NothingToSay = "não tem mais o que dizer";
    private const string Unwritten = "não foi possível escrever o e-mail; o erro está no registro do servidor";

    public async Task<Result<SiteMailRound>> HandleAsync(DeliverSiteMailsCommand command, CancellationToken cancellationToken)
    {
        var round = new SiteMailRound(0, 0);
        if (!post.IsOn) return Result<SiteMailRound>.Success(round);

        var now = clock.GetUtcNow();
        foreach (var mail in await outbox.TakeDueAsync(now, now + command.Hold, command.Batch, cancellationToken))
        {
            round = await DeliverAsync(mail, round, command, cancellationToken);
        }

        return Result<SiteMailRound>.Success(round);
    }

    private async Task<SiteMailRound> DeliverAsync(SiteMail mail, SiteMailRound round, DeliverSiteMailsCommand command, CancellationToken cancellationToken)
    {
        if (clock.GetUtcNow() - mail.CreatedAt > command.Shelf)
        {
            await outbox.PutOffAsync(mail.Id, null, Stale, cancellationToken);
            return round;
        }

        MailLetter? letter;
        try
        {
            letter = await WriterOf(mail.Kind).WriteAsync(mail.Reference, cancellationToken);
            if (letter is not null) await post.SendAsync(mail.Id, letter, cancellationToken);
        }
        catch (Exception error) when (!cancellationToken.IsCancellationRequested)
        {
            // whatever went wrong with this one, the others still leave; the mail server's own words help who looks at the queue,
            // and an error of ours only makes sense whole, in the log
            var refused = error is MailPostException;
            await outbox.PutOffAsync(mail.Id, SiteMailRetry.Next(mail.Attempts, command, clock.GetUtcNow()),
                refused ? $"o servidor de e-mail não aceitou: {error.Message}" : Unwritten, cancellationToken);
            return round with { Failed = round.Failed + 1, Broken = refused ? round.Broken : [.. round.Broken, new BrokenSiteMail(mail.Id, mail.Kind, error)] };
        }

        if (letter is null)
        {
            await outbox.PutOffAsync(mail.Id, null, NothingToSay, cancellationToken);
            return round;
        }

        await outbox.MarkSentAsync(mail.Id, clock.GetUtcNow(), cancellationToken);
        return round with { Sent = round.Sent + 1 };
    }

    private ISiteMailWriter WriterOf(SiteMailKind kind) =>
        writers.FirstOrDefault(writer => writer.Kind == kind) ?? throw new InvalidOperationException($"Nobody writes the e-mail {kind}.");
}
