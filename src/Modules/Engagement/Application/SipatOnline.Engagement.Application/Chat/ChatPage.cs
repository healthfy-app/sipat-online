using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Engagement.Application.Chat;

/// <summary><paramref name="Removed"/>: the messages of the group removed in the last minutes, for an open chat to hide them.</summary>
public sealed record ChatPage(IReadOnlyList<ChatMessage> Messages, IReadOnlyList<long> Removed, bool More);
