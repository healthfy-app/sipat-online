using SipatOnline.Engagement.Domain.Help;

namespace SipatOnline.Engagement.Application.Help;

/// <summary>How the help names what it shows: the status of a request, and the side of a message.</summary>
public static class HelpNames
{
    public static string Of(HelpStatus status) => status switch { HelpStatus.Waiting => "waiting", HelpStatus.Answered => "answered", _ => "closed" };

    public static string Of(HelpSide side) => side switch { HelpSide.Requester => "requester", HelpSide.Company => "company", _ => "operation" };
}
