using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using SipatOnline.Infrastructure.Persistence;
using SipatOnline.Infrastructure.Persistence.Tenancy;
using SipatOnline.Tenancy.Application.Market;
using SipatOnline.Tenancy.Domain.Market;

namespace SipatOnline.Tenancy.Infrastructure.Persistence;

public sealed class EfMarketCompanyStore(PlatformDbContext db, TimeProvider clock) : IMarketCompanyStore
{
    private static readonly Expression<Func<MarketCompanyEntity, MarketCompany>> Read = item => new MarketCompany(item.Id, item.RegisteredAt, item.Name,
        item.CityCode, (MarketCompanySize)item.Size, item.Contact, item.Source, item.SourceUrl, item.Note, item.Address,
        new MarketFigures(item.Activity, item.Capital, item.OpenedIn, item.Employees));

    public Task<MarketCompany?> FindAsync(Guid id, CancellationToken cancellationToken) =>
        db.MarketCompanies.AsNoTracking().Where(item => item.Id == id).Select(Read).SingleOrDefaultAsync(cancellationToken);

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
        var there = (await Named([.. companies.Select(MarketCompanyName.Of)]).ToListAsync(cancellationToken))
            .ToLookup(item => MarketCompanyName.Of(item.Name, item.CityCode));
        var completed = 0;
        foreach (var company in companies)
        {
            foreach (var kept in there[MarketCompanyName.Of(company)])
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

    public async Task<IReadOnlyList<MarketCompanyName>> ThereAsync(IReadOnlyCollection<MarketCompanyName> names, CancellationToken cancellationToken)
    {
        var there = await Named(names).AsNoTracking().Select(item => new { item.Name, item.CityCode }).ToListAsync(cancellationToken);
        // the query matches a name in any of the cities asked for; which city it is of is seen here
        return [.. there.Select(item => MarketCompanyName.Of(item.Name, item.CityCode)).Intersect(names)];
    }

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
            var pattern = SearchPattern.Containing(query.Search);
            chosen = chosen.Where(item => EF.Functions.ILike(item.Name, pattern, SearchPattern.Escape));
        }

        var total = await chosen.CountAsync(cancellationToken);
        var ordered = query.Order == MarketOrder.Capital
            ? chosen.OrderByDescending(item => item.Capital ?? -1).ThenBy(item => item.Name)
            : chosen.OrderBy(item => item.Name);
        var items = await ordered.ThenBy(item => item.Id).Skip(query.Skip).Take(take)
            .Select(Read).ToListAsync(cancellationToken);
        return new MarketCompanyPage(total, items);
    }

    /// <summary>The companies with one of these names in one of their cities: the index of the city finds them, and only the ones asked for are read.</summary>
    private IQueryable<MarketCompanyEntity> Named(IReadOnlyCollection<MarketCompanyName> wanted)
    {
        var cities = wanted.Select(item => item.CityCode).Distinct().ToArray();
        var names = wanted.Select(item => item.Name).Distinct().ToArray();
        return db.MarketCompanies.Where(item => cities.Contains(item.CityCode) && names.Contains(item.Name.ToUpper()));
    }

    /// <summary>The companies the filter lets through, on the map and in the list alike.</summary>
    private IQueryable<MarketCompanyEntity> Chosen(MarketFilter filter)
    {
        var chosen = db.MarketCompanies.AsNoTracking();
        if (filter.Sector is { } sector) chosen = OfSector(chosen, sector);
        if (filter.PeopleFrom is not null || filter.PeopleTo is not null) chosen = WithPeople(chosen, filter);
        if (filter.CapitalFrom is { } least) chosen = chosen.Where(item => item.Capital >= least);
        if (filter.CapitalTo is { } most) chosen = chosen.Where(item => item.Capital < most);
        if (filter.OpenedUntil is { } year) chosen = chosen.Where(item => item.OpenedIn <= year);
        if (filter.Channel is { } channel) chosen = ReachedBy(chosen, channel);
        if (filter.Letters is { } letters) chosen = WrittenTo(chosen, letters);
        return chosen;
    }

    private static IQueryable<MarketCompanyEntity> OfSector(IQueryable<MarketCompanyEntity> companies, MarketSector sector)
    {
        var divisions = MarketSectors.Divisions(sector);
        return companies.Where(item => item.Activity != null && divisions.Contains(item.Activity.Value / MarketSectors.ActivitiesOfDivision));
    }

    /// <summary>By the people at work or, where only the size is known, by the size.</summary>
    private static IQueryable<MarketCompanyEntity> WithPeople(IQueryable<MarketCompanyEntity> companies, MarketFilter filter)
    {
        var (from, to) = (filter.PeopleFrom ?? 0, filter.PeopleTo ?? int.MaxValue);
        var sizes = MarketCompanyRules.SizesWithin(from, to, filter.PeopleUnknown).Select(size => (int)size).ToArray();
        return companies.Where(item =>
            (item.Employees != null && item.Employees >= from && item.Employees <= to) || (item.Employees == null && sizes.Contains(item.Size)));
    }

    private static IQueryable<MarketCompanyEntity> ReachedBy(IQueryable<MarketCompanyEntity> companies, MarketChannel channel) => channel switch
    {
        MarketChannel.Email => companies.Where(item => item.Contact != null && EF.Functions.Like(item.Contact, "%@%")),
        // a mobile number, "(19) 99999-0000": nine digits that start with nine
        MarketChannel.WhatsApp => companies.Where(item => item.Contact != null && EF.Functions.Like(item.Contact, "%(__) 9____-____%")),
        _ => companies,
    };

    private IQueryable<MarketCompanyEntity> WrittenTo(IQueryable<MarketCompanyEntity> companies, MarketLetters letters)
    {
        var week = clock.GetUtcNow().AddDays(-MarketCompanyRules.WaitingDays);
        var written = db.CompanyLetters.Select(letter => letter.CompanyId);
        var lately = db.CompanyLetters.Where(letter => letter.WrittenAt >= week).Select(letter => letter.CompanyId);
        return letters switch
        {
            MarketLetters.None => companies.Where(item => !written.Contains(item.Id)),
            MarketLetters.Written => companies.Where(item => written.Contains(item.Id)),
            _ => companies.Where(item => written.Contains(item.Id) && !lately.Contains(item.Id)),
        };
    }
}
