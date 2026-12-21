namespace SipatOnline.Engagement.Application.Chat;

/// <summary>What the chat shows of the person themselves: their picture, whether they confirmed the notice, whether they are silenced.</summary>
public sealed record ChatStanding(string? Picture, bool Accepted, bool Muted);
