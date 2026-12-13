namespace SipatOnline.Tenancy.Endpoints.Entries;

/// <summary>Where the operation puts the entry of a company: Waiting, Allowed or Blocked.</summary>
public sealed record ChangeEntryRequest(string? Entry);
