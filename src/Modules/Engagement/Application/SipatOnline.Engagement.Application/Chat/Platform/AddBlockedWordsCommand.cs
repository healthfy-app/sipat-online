namespace SipatOnline.Engagement.Application.Chat.Platform;

public sealed record AddBlockedWordsCommand(IReadOnlyCollection<string>? Words);
