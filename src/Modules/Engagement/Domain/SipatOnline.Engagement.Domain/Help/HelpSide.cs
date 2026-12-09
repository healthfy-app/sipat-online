namespace SipatOnline.Engagement.Domain.Help;

/// <summary>Which side of a request wrote a message.</summary>
public enum HelpSide
{
    Requester = 0,
    Company = 1,

    /// <summary>The operation (shown as "Equipe SIPAT Online", whoever of it wrote).</summary>
    Operation = 2
}
