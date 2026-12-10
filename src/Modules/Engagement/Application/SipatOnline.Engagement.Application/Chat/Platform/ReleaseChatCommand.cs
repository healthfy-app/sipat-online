namespace SipatOnline.Engagement.Application.Chat.Platform;

/// <summary>The case is over: what was preserved of the company in these days goes back to the normal time.</summary>
public sealed record ReleaseChatCommand(Guid CompanyId, DateOnly From, DateOnly To);
