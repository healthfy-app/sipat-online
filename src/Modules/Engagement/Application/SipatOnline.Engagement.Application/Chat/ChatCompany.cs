namespace SipatOnline.Engagement.Application.Chat;

/// <summary>A company as the chat reads it. <paramref name="InPlan"/>: its plan has the chat.</summary>
public sealed record ChatCompany(bool IsActive, bool InPlan, bool ChatEnabled, bool HelpDisabled)
{
    public bool HasChat => IsActive && ChatEnabled && InPlan;

    public bool HasHelp => IsActive && !HelpDisabled;
}
