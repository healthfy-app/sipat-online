using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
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

        // the map draws this: a few hundred numbers, however many companies there are
        market.MapGet("/market-companies/cities", async (
                [AsParameters] MarketFilterRequest filter, IUseCase<CountMarketCompaniesQuery, IReadOnlyList<MarketCityCount>> count, CancellationToken cancellationToken) =>
            (await count.HandleAsync(new CountMarketCompaniesQuery(filter.Filter()), cancellationToken)).ToHttp(cities => Results.Ok(cities)))
            .WithName("CountMarketCompanies");

        market.MapGet("/market-companies", async (
                int? state, int? city, string? search, int? skip, string? order, [AsParameters] MarketFilterRequest filter,
                IUseCase<ListMarketCompaniesQuery, MarketCompanyPage> list, CancellationToken cancellationToken) =>
            (await list.HandleAsync(new ListMarketCompaniesQuery(state, city, search, skip ?? 0, filter.Filter(),
                MarketFilterRequest.Word<MarketOrder>(order) ?? MarketOrder.Name), cancellationToken)).ToHttp(page => Results.Ok(new
                {
                    page.Total,
                    Items = page.Items.Select(company => new
                    {
                        company.Id,
                        company.RegisteredAt,
                        company.Name,
                        company.CityCode,
                        Size = company.Size.ToString().ToLowerInvariant(),
                        company.Contact,
                        company.Source,
                        company.SourceUrl,
                        company.Note,
                        company.Address,
                        company.Figures?.Activity,
                        company.Figures?.Capital,
                        company.Figures?.OpenedIn,
                        company.Figures?.Employees,
                    }),
                })))
            .WithName("ListMarketCompanies");

        market.MapPost("/market-companies", async (
                MarketCompanyRequest request, IUseCase<RegisterMarketCompanyCommand, Guid> register, CancellationToken cancellationToken) =>
            (await register.HandleAsync(request.Command(), cancellationToken)).ToHttp(id => Results.Ok(new { id })))
            .WithName("RegisterMarketCompany");

        // many at once; the ones on the map already only gain the figures they lacked
        market.MapPost("/market-companies/batch", async (
                MarketCompaniesRequest request, IUseCase<RegisterMarketCompaniesCommand, MarketCompaniesAdded> register, CancellationToken cancellationToken) =>
            (await register.HandleAsync(new RegisterMarketCompaniesCommand((request.Companies ?? []).Select(company => company.Command()).ToArray()), cancellationToken))
                .ToHttp(added => Results.Ok(added)))
            .WithName("RegisterMarketCompanies");

        market.MapPut("/market-companies/{id:guid}/employees", async (
                Guid id, ChangeMarketEmployeesRequest request, IUseCase<ChangeMarketEmployeesCommand, Done> change, CancellationToken cancellationToken) =>
            (await change.HandleAsync(new ChangeMarketEmployeesCommand(id, request.Employees), cancellationToken)).ToHttp(_ => Results.NoContent()))
            .WithName("ChangeMarketEmployees");

        market.MapDelete("/market-companies/{id:guid}", async (Guid id, IUseCase<RemoveMarketCompanyCommand, Done> remove, CancellationToken cancellationToken) =>
            (await remove.HandleAsync(new RemoveMarketCompanyCommand(id), cancellationToken)).ToHttp(_ => Results.NoContent()))
            .WithName("RemoveMarketCompany");

        return endpoints;
    }
}
