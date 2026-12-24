using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Engagement.Application.Chat;

/// <summary>A group of the chat: "geral" (the whole company) or a unit's id. <paramref name="Unread"/> stops at the most the screens show.</summary>
public sealed record ChatGroup(string Id, string Name, int Unread, long LastId);
