using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Sipats.Application.Calendar;

/// <summary>
/// Finds, by a piece of its name, a company the calendar is showing: one with some training, and what the calendar hides
/// the search does not find either (a company of demonstration, or one that has only drafts).
/// </summary>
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
        var found = (await calendar.ListCompaniesAsync(query.Choice.Drafts, cancellationToken))
            .Where(company => query.Choice.ShowsCompany(company.IsDemo) && Portuguese.Finds(company.Name, search))
            .ToList();
        return Result<FoundCalendarCompanies>.Success(new FoundCalendarCompanies([.. found.Take(Most)], found.Count));
    }
}
