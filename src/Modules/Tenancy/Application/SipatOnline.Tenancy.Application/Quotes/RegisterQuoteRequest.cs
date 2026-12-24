using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Tenancy.Application.Mail;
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
        var name = QuoteRequestRules.Optional(command.Name);
        if (name is null || name.Length > QuoteRequestRules.NameLength) return Result<RegisteredQuote>.Failure(TenancyErrors.QuoteNameInvalid);

        var email = QuoteRequestRules.Optional(command.Email)?.ToLowerInvariant();
        if (email is null || !QuoteRequestRules.IsEmail(email)) return Result<RegisteredQuote>.Failure(TenancyErrors.QuoteEmailInvalid);

        var company = QuoteRequestRules.Optional(command.Company);
        var cnpj = QuoteRequestRules.Optional(command.Cnpj);
        var number = QuoteRequestRules.Optional(command.Number);
        if (!PlanCatalog.TryParse(command.Plan, out var plan) ||
            command.People is < 1 or > QuoteRequestRules.MaxPeople ||
            command.Value is < 0 or > QuoteRequestRules.MaxValue ||
            company?.Length > QuoteRequestRules.CompanyLength ||
            (cnpj is not null && !QuoteRequestRules.IsCnpjShaped(cnpj)) ||
            number is null || number.Length > QuoteRequestRules.NumberLength ||
            command.Delivery is null || !QuoteRequestRules.Deliveries.Contains(command.Delivery) ||
            command.Origin is null || !QuoteRequestRules.Origins.Contains(command.Origin))
        {
            return Result<RegisteredQuote>.Failure(TenancyErrors.QuoteInvalid);
        }

        if (command.Delivery == "email" && !SignedQuote.IsOurs(plan, command.People, command.Value, number))
            return Result<RegisteredQuote>.Failure(TenancyErrors.QuoteInvalid);

        // asked after every refusal, so that a refused request takes nothing from the ceilings. A full one holds its e-mail
        // back and nothing else: the quote is kept, saying so, and with it whom to call back
        var asked = command.Delivery == "email";
        var emailed = asked && ceiling.TryTake(QuoteRequestRules.Mailbox(email));
        var noticed = ceiling.TryTakeNotice();
        var request = new QuoteRequest(Guid.CreateVersion7(), clock.GetUtcNow(), name, email, company, cnpj, plan, command.People,
            decimal.Round(command.Value, 2), number, asked && !emailed ? QuoteRequestRules.HeldDelivery : command.Delivery, command.Origin);
        await using var transaction = await unitOfWork.BeginTransactionAsync(cancellationToken);
        await store.AddAsync(request, cancellationToken);
        if (noticed) await mails.AddAsync(SiteMailKind.QuoteRequested, request.Id, TimeSpan.Zero, cancellationToken);
        if (emailed) await mails.AddAsync(SiteMailKind.QuoteSent, request.Id, TimeSpan.Zero, cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return Result<RegisteredQuote>.Success(new(request.Id, emailed));
    }
}
