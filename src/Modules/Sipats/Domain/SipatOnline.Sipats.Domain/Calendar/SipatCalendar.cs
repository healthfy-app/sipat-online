namespace SipatOnline.Sipats.Domain.Calendar;

/// <summary>
/// What a calendar of trainings shows in its months. A company stays open after its trainings, until its last open day:
/// the last training it has out carries that day, so that the calendar goes on showing the company until it closes. A
/// company with none out has it on its last draft.
/// </summary>
public static class SipatCalendar
{
    /// <summary>The trainings with a day in the months, or with their company still open in them, in the order they start.</summary>
    /// <param name="trainings">Every training of a company that is still open when the months start: the last one is among them.</param>
    /// <param name="terms">The last open day of each company that has one.</param>
    public static IReadOnlyList<CalendarTraining> Of(CalendarSpan span, IEnumerable<CalendarTraining> trainings, IReadOnlyDictionary<Guid, DateOnly> terms)
    {
        var all = trainings.ToList();
        var closing = all
            .GroupBy(training => training.CompanyId)
            .Where(company => terms.ContainsKey(company.Key))
            .Select(company => LastOf(company).Id)
            .ToHashSet();

        return [.. all
            .Select(training => closing.Contains(training.Id) ? training with { CompanyOpenUntil = terms[training.CompanyId] } : training)
            .Where(training => span.Touches(training.When.First, training.Until))
            .OrderBy(training => training.When.First)
            .ThenBy(training => training.Title, StringComparer.Ordinal)
            .ThenBy(training => training.Id)];
    }

    /// <summary>One that is out before a draft; then the one that ends last and, between two that end together, the one that started later.</summary>
    private static CalendarTraining LastOf(IEnumerable<CalendarTraining> ofOneCompany) => ofOneCompany
        .OrderByDescending(training => training.IsOut)
        .ThenByDescending(training => training.When.Last)
        .ThenByDescending(training => training.When.First)
        .ThenBy(training => training.Id)
        .First();
}
