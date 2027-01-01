namespace SipatOnline.Tenancy.Domain.Entries;

/// <summary>A number at the top of the operation's screen that is a part of the pending ones, and can be listed alone (see <see cref="EntryNumbers"/>).</summary>
public enum EntryFigure
{
    /// <summary>To decide about now.</summary>
    Ready,

    /// <summary>It owes, and is still in time.</summary>
    Due,

    /// <summary>It owes, and is past its day.</summary>
    Late,
}
