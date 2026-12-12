namespace SipatOnline.Engagement.Application.Chat.Platform;

/// <summary>A company as the export names it, with its units.</summary>
public sealed record ChatArchiveCompany(string Name, string Key, IReadOnlyDictionary<Guid, string> Units);
