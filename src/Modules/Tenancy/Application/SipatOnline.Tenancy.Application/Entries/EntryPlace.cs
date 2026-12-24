namespace SipatOnline.Tenancy.Application.Entries;

/// <summary>What is left to do about an entry: decide, wait for the money, or nothing, because its company came in and paid or is out.</summary>
public enum EntryPlace
{
    /// <summary>It waits at the door, or was paid after the operation kept it out.</summary>
    Deciding,

    /// <summary>It came in, and has not paid.</summary>
    Owing,

    /// <summary>It came in and paid.</summary>
    Settled,

    /// <summary>It was kept out, or its money went back.</summary>
    Closed,
}
