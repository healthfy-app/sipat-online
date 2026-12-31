using SipatOnline.Engagement.Domain.Help;

namespace SipatOnline.Engagement.Application.Help.Lists;

/// <summary>The lists the screens ask for, by the names they use.</summary>
public static class HelpViews
{
    /// <summary>In the operation, what the people of the companies asked their administration.</summary>
    public const string Participants = "participants";

    /// <summary>In the operation, everything that was asked lately, by the companies and by their people: what the demand of the frequent questions counts.</summary>
    public const string Lately = "lately";

    /// <summary>waiting, answered or closed; anything else is every status.</summary>
    public static HelpStatus? StatusOf(string? view) => view switch
    {
        "waiting" => HelpStatus.Waiting,
        "answered" => HelpStatus.Answered,
        "closed" => HelpStatus.Closed,
        _ => null
    };

    public static IReadOnlyCollection<HelpStatus>? Only(HelpStatus? status) => status is { } one ? [one] : null;

    /// <summary>What the administration asked the operation: open (not closed yet), closed, or all.</summary>
    public static IReadOnlyCollection<HelpStatus>? OfSupport(string? view) => view switch
    {
        "open" => [HelpStatus.Waiting, HelpStatus.Answered],
        "closed" => [HelpStatus.Closed],
        _ => null
    };
}
