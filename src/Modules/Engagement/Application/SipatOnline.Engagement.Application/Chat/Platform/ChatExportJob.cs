using SipatOnline.Engagement.Domain.Chat;

namespace SipatOnline.Engagement.Application.Chat.Platform;

/// <summary>An export the operation may make: the company, the messages, the days, who asked and why, and whether to keep them.</summary>
public sealed record ChatExportJob(ChatArchiveCompany Company, ChatArchiveScope Scope, ChatPeriod Period, ChatExportOrder Order, bool Preserve, Guid Operator)
{
    /// <summary>The group as the file names it.</summary>
    public string Group => Scope.AllGroups ? ChatGroups.AllNames : Scope.Unit is { } unit ? Company.Units[unit] : ChatGroups.GeneralName;
}
