using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Sipats.Application.Calendar;

/// <summary>Finds, by a piece of its name, a company that has some training.</summary>
public sealed class FindCalendarCompanies(ICurrentActor actor, ITenantContext tenantContext, ISipatCalendarQueries calendar)
    : IUseCase<FindCalendarCompaniesQuery, FoundCalendarCompanies>
{
    /// <summary>As many as fit beside the calendar: with more than these, one more letter is quicker than reading them.</summary>
    public const int Most = 20;

    public async Task<Result<FoundCalendarCompanies>> HandleAsync(FindCalendarCompaniesQuery query, CancellationToken cancellationToken)
    {
        // inside a company the filter would show only that company's: the calendar is of all of them, or of nobody
        if (!PlatformOperation.IsAsking(actor, tenantContext)) return SipatCalendarErrors.Forbidden;

        var search = query.Search?.Trim();
        if (string.IsNullOrEmpty(search)) return Result<FoundCalendarCompanies>.Success(FoundCalendarCompanies.None);

        // compared here and not by the database, which tells "Dônima" from "Donima"
        var found = (await calendar.ListCompaniesAsync(cancellationToken)).Where(company => Portuguese.Finds(company.Name, search)).ToList();
        return Result<FoundCalendarCompanies>.Success(new FoundCalendarCompanies([.. found.Take(Most)], found.Count));
    }
}
