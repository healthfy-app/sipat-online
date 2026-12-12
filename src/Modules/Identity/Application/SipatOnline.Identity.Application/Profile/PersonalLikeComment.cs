namespace SipatOnline.Identity.Application.Profile;

/// <summary>What the person wrote on a like, and when.</summary>
public sealed record PersonalLikeComment(DateTimeOffset? EscritoEm, string? Texto);
