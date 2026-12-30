namespace SipatOnline.Sipats.Domain.Calendar;

/// <summary>
/// The time a company is on the calendar, as one line of it: the days it has training on, and the stretches it is there
/// for, each from the first day of a training to the last one it can be taken on or, on the training that carries it, to
/// the day the company closes. Trainings that meet are one stretch; with days between them, they are two.
/// </summary>
/// <param name="Held">The days of the months with a training held on them, in order.</param>
/// <param name="Stretches">In order and whole: a stretch that started before the months, or ends after them, says so.</param>
/// <param name="Trainings">How many trainings of the company are in the months.</param>
/// <param name="IsOut">Some of them is out for its participants; with none, all of this is still a plan.</param>
public sealed record CompanyPeriod(Guid CompanyId, IReadOnlyList<DateOnly> Held, IReadOnlyList<CalendarStretch> Stretches, int Trainings, bool IsOut)
{
    /// <summary>
    /// The order of the lines: the companies with training in the months first, by the day it starts in them; after
    /// these, the ones that are only open, by the day their stretch started.
    /// </summary>
    public static IComparer<CompanyPeriod> ByStart { get; } = Comparer<CompanyPeriod>.Create((one, other) =>
        one.HasTraining != other.HasTraining ? other.HasTraining.CompareTo(one.HasTraining) : one.Starts.CompareTo(other.Starts));

    /// <summary>Some training is held in the months; otherwise the company is only open in them.</summary>
    public bool HasTraining => Held.Count > 0;

    /// <summary>Where the line starts: the first day of training in the months or, with none, the day its first stretch started.</summary>
    public DateOnly Starts => HasTraining ? Held[0] : Stretches[0].First;

    /// <summary>The periods of the companies some trainings are of, one for each company.</summary>
    /// <param name="trainings">The trainings on the calendar in the months, as <see cref="SipatCalendar.Of"/> says them.</param>
    public static IReadOnlyList<CompanyPeriod> Of(CalendarSpan span, IEnumerable<CalendarTraining> trainings) => [.. trainings
        .GroupBy(training => training.CompanyId)
        .Select(company => new CompanyPeriod(
            company.Key,
            [.. company.SelectMany(training => training.When.Held).Where(day => span.Touches(day, day)).Distinct().Order()],
            Joined(company.Select(training => new CalendarStretch(training.When.First, training.Until))),
            company.Count(),
            company.Any(training => training.IsOut)))];

    /// <summary>The stretches in order, with the ones that overlap, or follow one another with no day between, made one.</summary>
    private static IReadOnlyList<CalendarStretch> Joined(IEnumerable<CalendarStretch> stretches)
    {
        var joined = new List<CalendarStretch>();
        foreach (var stretch in stretches.OrderBy(stretch => stretch.First).ThenBy(stretch => stretch.Last))
        {
            if (joined.Count > 0 && stretch.First <= joined[^1].Last.AddDays(1))
            {
                if (stretch.Last > joined[^1].Last) joined[^1] = joined[^1] with { Last = stretch.Last };
            }
            else
            {
                joined.Add(stretch);
            }
        }
        return joined;
    }
}
