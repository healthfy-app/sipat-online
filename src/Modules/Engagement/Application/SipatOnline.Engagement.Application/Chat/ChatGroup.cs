using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Engagement.Application.Chat;

/// <summary>A group of the chat: "geral" (the whole company) or a unit's id.</summary>
public sealed record ChatGroup(string Id, string Name, int Unread, long LastId);
