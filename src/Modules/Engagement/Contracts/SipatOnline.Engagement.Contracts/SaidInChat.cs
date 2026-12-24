namespace SipatOnline.Engagement.Contracts;

/// <summary>A message of the chat; one taken away is told as such.</summary>
public sealed record SaidInChat(DateTimeOffset SentAt, string Body, bool Removed);
