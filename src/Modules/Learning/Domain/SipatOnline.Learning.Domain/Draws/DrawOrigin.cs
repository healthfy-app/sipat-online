namespace SipatOnline.Learning.Domain.Draws;

/// <summary>Whose a draw is, in which training, when it was made and by whom.</summary>
public sealed record DrawOrigin(Guid TenantId, Guid SipatEventId, DateTimeOffset At, string By);
