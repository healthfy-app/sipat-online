namespace SipatOnline.Sipats.Contracts;

/// <summary>A training that is out: whose it is, its name and from when to when it runs.</summary>
public sealed record PublishedTraining(Guid Id, Guid CompanyId, string Title, DateTimeOffset StartsAt, DateTimeOffset EndsAt);
