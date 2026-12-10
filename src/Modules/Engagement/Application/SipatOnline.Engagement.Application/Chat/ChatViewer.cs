using SipatOnline.BuildingBlocks.Application;

namespace SipatOnline.Engagement.Application.Chat;

/// <summary>Who is in the chat of the company of the address: one of its people, or the operation inside it.</summary>
/// <param name="UnitId">The person's own unit; none for the operation.</param>
/// <param name="Available">The plan has the chat and the operation turned it on.</param>
/// <param name="HelpEnabled">The company is active and its help is on.</param>
public sealed record ChatViewer(Guid Tenant, Guid User, string Name, Guid? UnitId, bool Operation, CompanyReach Reach, bool Available, bool HelpEnabled)
{
    /// <summary>Moderates something of the chat.</summary>
    public bool Moderates => Reach.Manages;

    /// <summary>Is in the group of this unit: their own, one they reach, or every one.</summary>
    public bool IsIn(Guid unit) => Reach.Covers(unit) || unit == UnitId;
}
