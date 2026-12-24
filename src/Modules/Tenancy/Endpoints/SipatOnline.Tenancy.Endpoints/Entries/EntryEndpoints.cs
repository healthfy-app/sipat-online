using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Routing;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Endpoints;
using SipatOnline.Tenancy.Application.Entries;
using SipatOnline.Tenancy.Endpoints.Orders;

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

        entries.MapGet("/", async Task<IResult> (
                [AsParameters] EntryListRequest asked, IUseCase<ReadEntryPageQuery, EntryPage> read, IUseCase<ListEntriesQuery, EntryBook> list,
                CancellationToken cancellationToken) =>
            asked.Page() is { } page
                ? (await read.HandleAsync(new ReadEntryPageQuery(asked.Filter(), page), cancellationToken)).ToHttp(found => TypedResults.Ok(EntryPageAnswer.Of(found)))
                : (await list.HandleAsync(new ListEntriesQuery(), cancellationToken)).ToHttp(book => TypedResults.Ok(EntryBookAnswer.Of(book))))
            .Produces<EntryPageAnswer>()
            .WithName("ListEntries");

        entries.MapGet("/waiting", async (IUseCase<CountWaitingEntriesQuery, int> count, CancellationToken cancellationToken) =>
            (await count.HandleAsync(new CountWaitingEntriesQuery(), cancellationToken)).ToHttp(waiting => TypedResults.Ok(new WaitingEntriesAnswer(waiting))))
            .WithName("CountWaitingEntries");

        entries.MapPut("/{id:guid}/entry", async (
                Guid id, ChangeEntryRequest request, IUseCase<ChangeEntryCommand, EntryLine> change, CancellationToken cancellationToken) =>
            (await change.HandleAsync(new ChangeEntryCommand(id, request.Entry), cancellationToken)).ToHttp(Line))
            .WithName("ChangeEntry");

        entries.MapPut("/{id:guid}/payment", async (
                Guid id, SayPaymentRequest request, IUseCase<SayPaymentCommand, EntryLine> say, CancellationToken cancellationToken) =>
            (await say.HandleAsync(new SayPaymentCommand(id, request.Payment), cancellationToken)).ToHttp(Line))
            .WithName("SayEntryPayment");

        // "Juntar à empresa {empresa}": an order of a customer bought through the common checkout becomes another SIPAT of its company
        entries.MapPost("/{orderId:guid}/join/{companyId:guid}", async (
                Guid orderId, Guid companyId, IUseCase<JoinOrderToCompanyCommand, EntryLine> join, CancellationToken cancellationToken) =>
            (await join.HandleAsync(new JoinOrderToCompanyCommand(orderId, companyId), cancellationToken)).ToHttp(Line))
            .WithName("JoinEntryToCompany");

        return endpoints;
    }

    private static Ok<OrderLineAnswer> Line(EntryLine line) => TypedResults.Ok(OrderLineAnswer.Of(line));
}
