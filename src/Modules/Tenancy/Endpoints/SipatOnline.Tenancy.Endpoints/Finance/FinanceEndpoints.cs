using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.BuildingBlocks.Endpoints;
using SipatOnline.Tenancy.Application.Finance;
using SipatOnline.Tenancy.Domain.Finance;

namespace SipatOnline.Tenancy.Endpoints.Finance;

/// <summary>
/// The operation's finance: the year in sales, and the sales made outside the site, which it writes, corrects and takes
/// away. Only the operation on its own address gets an answer; each use case checks it again.
/// </summary>
public static class FinanceEndpoints
{
    public static IEndpointRouteBuilder MapFinanceEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var platform = endpoints.MapGroup("/api/platform").RequireAuthorization("ManagePlatform").WithTags("Platform operations");

        platform.MapGet("/finance", async (int? year, IUseCase<GetFinanceReportQuery, FinanceReport> read, CancellationToken cancellationToken) =>
            (await read.HandleAsync(new GetFinanceReportQuery(year), cancellationToken)).ToHttp(report => TypedResults.Ok(FinanceAnswer.Of(report))))
            .WithName("GetFinanceReport");

        platform.MapPost("/finance/sales", async (
                DirectSaleRequest request, IUseCase<RegisterDirectSaleCommand, Guid> register, CancellationToken cancellationToken) =>
            (await register.HandleAsync(new RegisterDirectSaleCommand(request.CompanyId, Terms(request)), cancellationToken))
                .ToHttp(id => TypedResults.Ok(new IdAnswer(id))))
            .WithName("RegisterDirectSale");

        platform.MapPut("/finance/sales/{id:guid}", async (
                Guid id, DirectSaleRequest request, IUseCase<ChangeDirectSaleCommand, Done> change, CancellationToken cancellationToken) =>
            (await change.HandleAsync(new ChangeDirectSaleCommand(id, Terms(request)), cancellationToken)).ToHttp(_ => TypedResults.NoContent()))
            .WithName("ChangeDirectSale");

        platform.MapDelete("/finance/sales/{id:guid}", async (
                Guid id, IUseCase<RemoveDirectSaleCommand, Done> remove, CancellationToken cancellationToken) =>
            (await remove.HandleAsync(new RemoveDirectSaleCommand(id), cancellationToken)).ToHttp(_ => TypedResults.NoContent()))
            .WithName("RemoveDirectSale");

        return endpoints;
    }

    private static DirectSaleTerms Terms(DirectSaleRequest request) =>
        new(request.Value, request.People, request.Day, request.Received, request.Note);
}
