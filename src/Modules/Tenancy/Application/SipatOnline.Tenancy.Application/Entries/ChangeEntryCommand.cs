namespace SipatOnline.Tenancy.Application.Entries;

/// <summary>The operation lets a company in, keeps it out or puts it back to wait. <paramref name="Entry"/> is one of EntryStatus, by name.</summary>
public sealed record ChangeEntryCommand(Guid Id, string? Entry);
