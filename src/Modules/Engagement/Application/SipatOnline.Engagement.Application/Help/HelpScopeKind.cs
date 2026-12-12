namespace SipatOnline.Engagement.Application.Help;

/// <summary>Which requests are in reach.</summary>
public enum HelpScopeKind
{
    /// <summary>What a person asked the administration of their company.</summary>
    Mine,

    /// <summary>What the people of the company asked that is theirs to answer.</summary>
    ToAnswer,

    /// <summary>What the administration of the company asked the operation.</summary>
    Support,

    /// <summary>Everything, of every company: the operation at its own address.</summary>
    Everything
}
