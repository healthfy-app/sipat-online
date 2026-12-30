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
    public static IReadOnlyList<CalendarTraining> Of(CalendarSpan span, IEnumerable<CalendarTraining> trainings, IReadOnlyDictionary<Guid, DateOnly> terms) =>
        InOrder(WithClosingDays(trainings, terms).Where(training => span.Touches(training.When.First, training.Until)));

    /// <summary>
    /// The same trainings whole, of any month, in the order they start: what a company alone on the calendar shows. The
    /// last one it has out carries the day it closes here too, so the company is on its own calendar for as long as the
    /// months say it is on theirs.
    /// </summary>
    /// <param name="trainings">Every training there is to show of the companies.</param>
    /// <param name="terms">The last open day of each company that has one.</param>
    public static IReadOnlyList<CalendarTraining> Whole(IEnumerable<CalendarTraining> trainings, IReadOnlyDictionary<Guid, DateOnly> terms) =>
        InOrder(WithClosingDays(trainings, terms));

    /// <summary>
    /// The trainings with a day of their own from <paramref name="first"/> to <paramref name="last"/>, in the order they
    /// start. It is for what is asked of the days themselves (how many companies, who they are): the day a company closes
    /// is not among them, and no training carries it.
    /// </summary>
    public static IReadOnlyList<CalendarTraining> Between(DateOnly first, DateOnly last, IEnumerable<CalendarTraining> trainings) =>
        InOrder(trainings.Where(training => training.When.First <= last && training.When.Last >= first));

    /// <summary>The order of the calendar: who starts first and, among those, by name.</summary>
    private static IReadOnlyList<CalendarTraining> InOrder(IEnumerable<CalendarTraining> trainings) => [.. trainings
        .OrderBy(training => training.When.First)
        .ThenBy(training => training.Title, StringComparer.Ordinal)
        .ThenBy(training => training.Id)];

    /// <summary>The trainings, with the day its company closes on the last one of each company that has a term.</summary>
    private static IEnumerable<CalendarTraining> WithClosingDays(IEnumerable<CalendarTraining> trainings, IReadOnlyDictionary<Guid, DateOnly> terms)
    {
        var all = trainings.ToList();
        var closing = all
            .GroupBy(training => training.CompanyId)
            .Where(company => terms.ContainsKey(company.Key))
            .Select(company => LastOf(company).Id)
            .ToHashSet();

        return all.Select(training => closing.Contains(training.Id) ? training with { CompanyOpenUntil = terms[training.CompanyId] } : training);
    }

    /// <summary>One that is out before a draft; then the one that ends last and, between two that end together, the one that started later.</summary>
    private static CalendarTraining LastOf(IEnumerable<CalendarTraining> ofOneCompany) => ofOneCompany
        .OrderByDescending(training => training.IsOut)
        .ThenByDescending(training => training.When.Last)
        .ThenByDescending(training => training.When.First)
        .ThenBy(training => training.Id)
        .First();
}
