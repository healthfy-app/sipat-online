using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Engagement.Application.Chat;

/// <param name="Group">"todos", "geral" or a unit's id.</param>
public sealed record ChatExportRequest(DateOnly From, DateOnly To, string? Group, string? RequestedBy, string? Reason, bool Preserve);
