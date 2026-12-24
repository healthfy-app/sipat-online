using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Engagement.Application.Mutes;

/// <summary>How the place it was asked from (the chat, or the comments) says no: each has its own codes, and its page reads them.</summary>
public sealed record MuteRefusals(DomainError Self, DomainError NoPerson);
