using SipatOnline.BuildingBlocks.Application;

namespace SipatOnline.Engagement.Application.Mutes;

/// <summary>Who silences whom (or lets write again), in which company, how far they reach there and, when said, why.</summary>
public sealed record MuteOrder(Guid Tenant, Guid By, CompanyReach Reach, Guid Person, bool Muted, string? Reason);
