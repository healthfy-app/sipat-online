using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Endpoints;
using SipatOnline.Tenancy.Application.Entries;

namespace SipatOnline.Tenancy.Endpoints.Entries;

/// <summary>
/// The companies that asked to come in before the payment. The entry and the payment are changed apart, each by its own
/// route: letting a company in says nothing of its money. Only the operation on its own address gets an answer; each use
/// case checks it again.
/// </summary>
public static class EntryEndpoints
{
    public static IEndpointRouteBuilder MapEntryEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var entries = endpoints.MapGroup("/api/platform/entries").RequireAuthorization("ManagePlatform").WithTags("Platform operations");

        entries.MapGet("/", async (IUseCase<ListEntriesQuery, EntryBook> list, CancellationToken cancellationToken) =>
            (await list.HandleAsync(new ListEntriesQuery(), cancellationToken)).ToHttp(book => Results.Ok(new { book.ChatAddress, Entries = book.Lines.Select(Line) })))
            .WithName("ListEntries");

        entries.MapGet("/waiting", async (IUseCase<CountWaitingEntriesQuery, int> count, CancellationToken cancellationToken) =>
            (await count.HandleAsync(new CountWaitingEntriesQuery(), cancellationToken)).ToHttp(waiting => Results.Ok(new { waiting })))
            .WithName("CountWaitingEntries");

        entries.MapPut("/{id:guid}/entry", async (
                Guid id, ChangeEntryRequest request, IUseCase<ChangeEntryCommand, EntryLine> change, CancellationToken cancellationToken) =>
            (await change.HandleAsync(new ChangeEntryCommand(id, request.Entry), cancellationToken)).ToHttp(line => Results.Ok(Line(line))))
            .WithName("ChangeEntry");

        entries.MapPut("/{id:guid}/payment", async (
                Guid id, SayPaymentRequest request, IUseCase<SayPaymentCommand, EntryLine> say, CancellationToken cancellationToken) =>
            (await say.HandleAsync(new SayPaymentCommand(id, request.Payment), cancellationToken)).ToHttp(line => Results.Ok(Line(line))))
            .WithName("SayEntryPayment");

        // "Juntar à empresa {empresa}": an order of a customer bought through the common checkout becomes another SIPAT of its company
        entries.MapPost("/{orderId:guid}/join/{companyId:guid}", async (
                Guid orderId, Guid companyId, IUseCase<JoinOrderToCompanyCommand, EntryLine> join, CancellationToken cancellationToken) =>
            (await join.HandleAsync(new JoinOrderToCompanyCommand(orderId, companyId), cancellationToken)).ToHttp(line => Results.Ok(Line(line))))
            .WithName("JoinEntryToCompany");

        return endpoints;
    }

    private static object Line(EntryLine line) => new
    {
        line.Order.Id,
        line.Order.Number,
        line.Order.CreatedAt,
        line.Order.Buyer.Company,
        line.Order.Buyer.Cnpj,
        line.Order.Buyer.Key,
        line.Order.Buyer.Name,
        line.Order.Buyer.Email,
        line.Order.Buyer.Phone,
        Plan = line.Order.Plan.ToString(),
        line.Order.People,
        line.Order.Value,
        Method = line.Order.Method.ToString(),
        Entry = line.Order.Entry.ToString(),
        line.Order.EntryAt,
        // none while the buyer has not created the password: the company is only born then
        line.Order.CompanyId,
        // another SIPAT of a company that exists: "Renovação · {empresa}", never a portal to open
        Renewal = line.Order.IsRenewal,
        // the CNPJ bought before and has this company: "CNPJ de cliente: {empresa}", and the operation may join the order to it
        KnownCompany = line.Known is { } known ? new { known.Id, known.Name } : null,
        Payment = line.Order.Payment.ToString(),
        line.Order.PaidAt,
        line.Order.PaidByHand,
        PaidAfterBlocked = line.Order.IsPaidAfterBlocked,
        Boleto = line.Order.Charge is { Boleto: { } slip } charge ? new { slip.Text, slip.DueOn, charge.LastDay, Over = line.IsOver } : null,
        Overdue = line.IsOverdue,
    };
}
