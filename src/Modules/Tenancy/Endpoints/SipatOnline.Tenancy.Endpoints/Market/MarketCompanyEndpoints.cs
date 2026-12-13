using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Endpoints;
using SipatOnline.Tenancy.Application.Market;

namespace SipatOnline.Tenancy.Endpoints.Market;

/// <summary>
/// The companies of the market, for the operation's map: it reads them, writes one down and takes one away. Only the
/// operation on its own address gets an answer; each use case checks it again.
/// </summary>
public static class MarketCompanyEndpoints
{
    public static IEndpointRouteBuilder MapMarketCompanyEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var market = endpoints.MapGroup("/api/platform").RequireAuthorization("ManagePlatform").WithTags("Platform operations");

        market.MapGet("/market-companies", async (IUseCase<ListMarketCompaniesQuery, IReadOnlyList<MarketCompany>> list, CancellationToken cancellationToken) =>
            (await list.HandleAsync(new ListMarketCompaniesQuery(), cancellationToken)).ToHttp(companies => Results.Ok(companies.Select(company => new
            {
                company.Id,
                company.RegisteredAt,
                company.Name,
                company.CityCode,
                Size = company.Size == MarketCompanySize.Medium ? "medium" : "small",
                company.Contact,
                company.Source,
                company.SourceUrl,
                company.Note,
            }))))
            .WithName("ListMarketCompanies");

        market.MapPost("/market-companies", async (
                MarketCompanyRequest request, IUseCase<RegisterMarketCompanyCommand, Guid> register, CancellationToken cancellationToken) =>
            (await register.HandleAsync(
                new RegisterMarketCompanyCommand(request.Name, request.CityCode, request.Size, request.Contact, request.Source, request.SourceUrl, request.Note),
                cancellationToken)).ToHttp(id => Results.Ok(new { id })))
            .WithName("RegisterMarketCompany");

        market.MapDelete("/market-companies/{id:guid}", async (Guid id, IUseCase<RemoveMarketCompanyCommand, bool> remove, CancellationToken cancellationToken) =>
            (await remove.HandleAsync(new RemoveMarketCompanyCommand(id), cancellationToken)).ToHttp(_ => Results.NoContent()))
            .WithName("RemoveMarketCompany");

        return endpoints;
    }
}
