using Microsoft.EntityFrameworkCore;
using SipatOnline.Infrastructure.Persistence;
using SipatOnline.Infrastructure.Persistence.Tenancy;
using SipatOnline.Tenancy.Application.Market;

namespace SipatOnline.Tenancy.Infrastructure.Persistence;

public sealed class EfMarketCompanyStore(PlatformDbContext db, TimeProvider clock) : IMarketCompanyStore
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
            Activity = company.Figures?.Activity,
            Capital = company.Figures?.Capital,
            OpenedIn = company.Figures?.OpenedIn,
            Employees = company.Figures?.Employees,
        }));
        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task<int> CompleteAsync(IReadOnlyCollection<MarketCompany> companies, CancellationToken cancellationToken)
    {
        var cities = companies.Select(item => item.CityCode).Distinct().ToArray();
        var there = (await db.MarketCompanies.Where(item => cities.Contains(item.CityCode)).ToListAsync(cancellationToken))
            .ToLookup(item => (item.CityCode, item.Name.ToUpperInvariant()));
        var completed = 0;
        foreach (var company in companies)
        {
            foreach (var kept in there[(company.CityCode, company.Name.ToUpperInvariant())])
            {
                kept.Activity ??= company.Figures?.Activity;
                kept.Capital ??= company.Figures?.Capital;
                kept.OpenedIn ??= company.Figures?.OpenedIn;
                if (kept.Employees is null && company.Figures?.Employees is { } employees)
                {
                    kept.Employees = employees;
                    kept.Size = (int)company.Size;
                }

                if (db.Entry(kept).State == EntityState.Modified) completed++;
            }
        }

        await db.SaveChangesAsync(cancellationToken);
        return completed;
    }

    public async Task<bool> ChangeEmployeesAsync(Guid id, int? employees, MarketCompanySize size, CancellationToken cancellationToken) =>
        await db.MarketCompanies.Where(item => item.Id == id).ExecuteUpdateAsync(
            company => company.SetProperty(item => item.Employees, employees).SetProperty(item => item.Size, (int)size), cancellationToken) > 0;

    public async Task<IReadOnlyList<MarketCompanyName>> NamesInAsync(IReadOnlyCollection<int> cityCodes, CancellationToken cancellationToken) =>
        await db.MarketCompanies.AsNoTracking().Where(item => cityCodes.Contains(item.CityCode))
            .Select(item => new MarketCompanyName(item.Name, item.CityCode)).ToListAsync(cancellationToken);

    public async Task<bool> RemoveAsync(Guid id, CancellationToken cancellationToken) =>
        await db.MarketCompanies.Where(item => item.Id == id).ExecuteDeleteAsync(cancellationToken) > 0;

    public async Task<IReadOnlyList<MarketCityCount>> CountAsync(MarketFilter filter, CancellationToken cancellationToken) =>
        await Chosen(filter).GroupBy(item => item.CityCode)
            .Select(city => new MarketCityCount(city.Key, city.Count())).ToListAsync(cancellationToken);

    public async Task<MarketCompanyPage> ListAsync(ListMarketCompaniesQuery query, int take, CancellationToken cancellationToken)
    {
        var chosen = Chosen(query.Filter);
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
        var ordered = query.Order == MarketOrder.Capital
            ? chosen.OrderByDescending(item => item.Capital ?? -1).ThenBy(item => item.Name)
            : chosen.OrderBy(item => item.Name);
        var items = await ordered.ThenBy(item => item.Id).Skip(query.Skip).Take(take)
            .Select(item => new MarketCompany(item.Id, item.RegisteredAt, item.Name, item.CityCode, (MarketCompanySize)item.Size, item.Contact, item.Source,
                item.SourceUrl, item.Note, item.Address, new MarketFigures(item.Activity, item.Capital, item.OpenedIn, item.Employees)))
            .ToListAsync(cancellationToken);
        return new MarketCompanyPage(total, items);
    }

    /// <summary>The companies the filter lets through, on the map and in the list alike.</summary>
    private IQueryable<MarketCompanyEntity> Chosen(MarketFilter filter)
    {
        var chosen = db.MarketCompanies.AsNoTracking();
        if (filter.Sector is { } sector)
        {
            var divisions = MarketSectors.Divisions(sector);
            chosen = chosen.Where(item => item.Activity != null && divisions.Contains(item.Activity.Value / MarketSectors.ActivitiesOfDivision));
        }

        if (filter.PeopleFrom is not null || filter.PeopleTo is not null)
        {
            // who has only a size is let through when that size and the range asked for meet
            var (from, to, unknown) = (filter.PeopleFrom ?? 0, filter.PeopleTo ?? int.MaxValue, filter.PeopleUnknown);
            var small = from <= 99 && to >= 20;
            var medium = from <= 499 && to >= 100;
            chosen = chosen.Where(item =>
                (item.Employees != null && item.Employees >= from && item.Employees <= to)
                || (item.Employees == null && ((small && item.Size == (int)MarketCompanySize.Small) || (medium && item.Size == (int)MarketCompanySize.Medium)
                    || (unknown && item.Size == (int)MarketCompanySize.Unknown))));
        }

        if (filter.CapitalFrom is { } least) chosen = chosen.Where(item => item.Capital >= least);
        if (filter.CapitalTo is { } most) chosen = chosen.Where(item => item.Capital < most);
        if (filter.OpenedUntil is { } year) chosen = chosen.Where(item => item.OpenedIn <= year);
        if (filter.Channel == MarketChannel.Email) chosen = chosen.Where(item => item.Contact != null && EF.Functions.Like(item.Contact, "%@%"));
        // a mobile number, "(19) 99999-0000": nine digits that start with nine
        if (filter.Channel == MarketChannel.WhatsApp) chosen = chosen.Where(item => item.Contact != null && EF.Functions.Like(item.Contact, "%(__) 9____-____%"));
        if (filter.Letters is { } letters)
        {
            var week = clock.GetUtcNow().AddDays(-MarketCompanyRules.WaitingDays);
            var written = db.CompanyLetters.Select(letter => letter.CompanyId);
            var lately = db.CompanyLetters.Where(letter => letter.WrittenAt >= week).Select(letter => letter.CompanyId);
            chosen = letters switch
            {
                MarketLetters.None => chosen.Where(item => !written.Contains(item.Id)),
                MarketLetters.Written => chosen.Where(item => written.Contains(item.Id)),
                _ => chosen.Where(item => written.Contains(item.Id) && !lately.Contains(item.Id)),
            };
        }

        return chosen;
    }
}
