namespace SipatOnline.Engagement.Application.Help.Counters;

/// <summary>Where someone is at the help: each side reaches its own requests, and writes as its own side.</summary>
public enum HelpCounter
{
    /// <summary>A person of the company, asking its administration.</summary>
    Person,

    /// <summary>The administration (or a coordinator) answering the people of the company.</summary>
    Desk,

    /// <summary>The administration asking the operation for support, and the operation inside the company answering it.</summary>
    Support,

    /// <summary>The operation at its own address, answering the support of every company.</summary>
    Operation
}
