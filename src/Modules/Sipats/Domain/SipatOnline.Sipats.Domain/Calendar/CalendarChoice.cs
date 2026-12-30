namespace SipatOnline.Sipats.Domain.Calendar;

/// <summary>What the operation wants on its calendar beside the trainings that are out: drafts, and companies of demonstration.</summary>
public sealed record CalendarChoice(bool Drafts, bool Demos)
{
    public static CalendarChoice Everything { get; } = new(Drafts: true, Demos: true);

    public bool Shows(bool isOut, bool isDemo) => ShowsTraining(isOut) && ShowsCompany(isDemo);

    /// <summary>A training that is out is always shown; a draft, when drafts are wanted.</summary>
    public bool ShowsTraining(bool isOut) => Drafts || isOut;

    /// <summary>A client is always shown; a company of demonstration, when those are wanted.</summary>
    public bool ShowsCompany(bool isDemo) => Demos || !isDemo;
}
