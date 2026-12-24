using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Engagement.Domain.Chat;

/// <summary>Who is in the chat of the company of the address: one of its people, or someone from outside inside it.</summary>
/// <param name="UnitId">The person's own unit; none for who comes from outside.</param>
/// <param name="Operation">Is of the operation, and speaks as its team.</param>
/// <param name="Available">The plan has the chat and the operation turned it on.</param>
/// <param name="HelpEnabled">The company is active and its help is on.</param>
public sealed record ChatViewer(Guid Tenant, Guid User, string Name, Guid? UnitId, bool Operation, CompanyReach Reach, bool Available, bool HelpEnabled)
{
    /// <summary>
    /// The manager of the company's partner: they read the groups as the participants do. They neither write nor moderate,
    /// and what was taken down is not theirs to read.
    /// </summary>
    public bool Partner => Reach.ForPartner;

    /// <summary>Is not one of the company's people: confirms no notice, and nobody of the company silences them.</summary>
    public bool Outside => Operation || Partner;

    /// <summary>Moderates something of the chat.</summary>
    public bool Moderates => Reach.Manages && !Partner;

    /// <summary>Reads what was done in the chat of the whole company; a coordinator does not.</summary>
    public bool Audits => Moderates && Reach.WholeCompany;

    /// <summary>Is in the group of this unit: their own, one they reach, or every one.</summary>
    public bool IsIn(Guid unit) => Reach.Covers(unit) || unit == UnitId;
}
