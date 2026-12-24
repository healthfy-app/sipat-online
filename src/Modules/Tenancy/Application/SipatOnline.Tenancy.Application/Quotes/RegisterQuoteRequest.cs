using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Tenancy.Application.Mail;
using SipatOnline.Tenancy.Domain.Contacts;
using SipatOnline.Tenancy.Domain.Quotes;

namespace SipatOnline.Tenancy.Application.Quotes;

/// <summary>
/// The site keeps the quote a visitor made and tells SIPAT Online about it. The visitor gives a name and an e-mail before
/// the PDF is made (Rafael Palma, 11/12/2026: RAFA-0004), so each quote that leaves the site has someone to call back.
/// It needs no session: anyone on the site makes a quote. The e-mail is asked with the quote, in one transaction, and leaves
/// afterwards: the visitor's PDF never waits for a mail server.
/// </summary>
public sealed class RegisterQuoteRequest(IQuoteRequestStore store, IQuoteMailCeiling ceiling, ISiteMailOutbox mails, IApplicationUnitOfWork unitOfWork, TimeProvider clock)
    : IUseCase<RegisterQuoteRequestCommand, RegisteredQuote>
{
    public async Task<Result<RegisteredQuote>> HandleAsync(RegisterQuoteRequestCommand command, CancellationToken cancellationToken)
    {
        var read = Read(command);
        if (!read.IsSuccess) return read.Error;
        var asked = read.Value;

        // asked after every refusal, so that a refused request takes nothing from the ceilings. A full one holds its e-mail
        // back and nothing else: the quote is kept, saying so, and with it whom to call back
        var byEmail = asked.Delivery == QuoteRequestRules.EmailDelivery;
        var emailed = byEmail && ceiling.TryTake(QuoteRequestRules.Mailbox(asked.Email));
        var noticed = ceiling.TryTakeNotice();
        var request = byEmail && !emailed ? asked with { Delivery = QuoteRequestRules.HeldDelivery } : asked;
        await using var transaction = await unitOfWork.BeginTransactionAsync(cancellationToken);
        await store.AddAsync(request, cancellationToken);
        if (noticed) await mails.AddAsync(SiteMailKind.QuoteRequested, request.Id, TimeSpan.Zero, cancellationToken);
        if (emailed) await mails.AddAsync(SiteMailKind.QuoteSent, request.Id, TimeSpan.Zero, cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return Result<RegisteredQuote>.Success(new(request.Id, emailed));
    }

    /// <summary>The quote as the visitor asked for it, or why it is not one of the site's.</summary>
    private Result<QuoteRequest> Read(RegisterQuoteRequestCommand command)
    {
        if (ContactRules.Name(command.Name) is not { } name) return TenancyErrors.QuoteNameInvalid;
        if (ContactRules.Email(command.Email) is not { } email) return TenancyErrors.QuoteEmailInvalid;

        var (company, cnpj) = (PlaceText.Clean(command.Company), PlaceText.Clean(command.Cnpj));
        if (!PlanCatalog.TryParse(command.Plan, out var plan) ||
            PlaceText.Clean(command.Number) is not { } number ||
            !QuoteRequestRules.TakesCompany(company, cnpj) ||
            !QuoteRequestRules.TakesFigures(command.People, command.Value, number) ||
            !QuoteRequestRules.TakesWay(command.Delivery, command.Origin) ||
            // by e-mail it goes out signed by us
            (command.Delivery == QuoteRequestRules.EmailDelivery && !SignedQuote.IsOurs(plan, command.People, command.Value, number)))
        {
            return TenancyErrors.QuoteInvalid;
        }

        return Result<QuoteRequest>.Success(new QuoteRequest(Guid.CreateVersion7(), clock.GetUtcNow(), name, email, company, cnpj, plan, command.People,
            decimal.Round(command.Value, 2), number, command.Delivery, command.Origin));
    }
}
