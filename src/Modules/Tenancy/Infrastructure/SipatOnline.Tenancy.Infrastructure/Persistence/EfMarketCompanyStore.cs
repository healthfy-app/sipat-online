using Microsoft.EntityFrameworkCore;
using SipatOnline.Infrastructure;
using SipatOnline.Infrastructure.Tenancy;
using SipatOnline.Tenancy.Application.Market;

namespace SipatOnline.Tenancy.Infrastructure.Persistence;

public sealed class EfMarketCompanyStore(PlatformDbContext db) : IMarketCompanyStore
{
    public async Task AddAsync(IReadOnlyCollection<MarketCompany> companies, CancellationToken cancellationToken)
    {
        db.MarketCompanies.AddRange(companies.Select(company => new MarketCompanyEntity
        {
            Id = company.Id,
            RegisteredAt = company.RegisteredAt,
            Name = company.Name,
            CityCode = company.CityCode,
            Size = (int)company.Size,
            Contact = company.Contact,
            Source = company.Source,
            SourceUrl = company.SourceUrl,
            Note = company.Note,
            Address = company.Address,
        }));
        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<MarketCompanyName>> NamesInAsync(IReadOnlyCollection<int> cityCodes, CancellationToken cancellationToken) =>
        await db.MarketCompanies.AsNoTracking().Where(item => cityCodes.Contains(item.CityCode))
            .Select(item => new MarketCompanyName(item.Name, item.CityCode)).ToListAsync(cancellationToken);

    public async Task<bool> RemoveAsync(Guid id, CancellationToken cancellationToken) =>
        await db.MarketCompanies.Where(item => item.Id == id).ExecuteDeleteAsync(cancellationToken) > 0;

    public async Task<IReadOnlyList<MarketCityCount>> CountAsync(CancellationToken cancellationToken) =>
        await db.MarketCompanies.AsNoTracking().GroupBy(item => item.CityCode)
            .Select(city => new MarketCityCount(city.Key, city.Count())).ToListAsync(cancellationToken);

    public async Task<MarketCompanyPage> ListAsync(ListMarketCompaniesQuery query, int take, CancellationToken cancellationToken)
    {
        var chosen = db.MarketCompanies.AsNoTracking();
        if (query.CityCode is { } city)
        {
            chosen = chosen.Where(item => item.CityCode == city);
        }
        else if (query.State is { } state)
        {
            // a range, so the index of the city code serves the state too
            var first = state * MarketCompanyRules.CitiesOfState;
            var next = first + MarketCompanyRules.CitiesOfState;
            chosen = chosen.Where(item => item.CityCode >= first && item.CityCode < next);
        }

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var pattern = $"%{query.Search.Trim().Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_")}%";
            chosen = chosen.Where(item => EF.Functions.ILike(item.Name, pattern, "\\"));
        }

        var total = await chosen.CountAsync(cancellationToken);
        var items = await chosen.OrderBy(item => item.Name).ThenBy(item => item.Id).Skip(query.Skip).Take(take)
            .Select(item => new MarketCompany(item.Id, item.RegisteredAt, item.Name, item.CityCode, (MarketCompanySize)item.Size, item.Contact, item.Source,
                item.SourceUrl, item.Note, item.Address))
            .ToListAsync(cancellationToken);
        return new MarketCompanyPage(total, items);
    }
}
