namespace SipatOnline.Identity.Application.Signup.Desk;

/// <summary>"Não é da minha unidade".</summary>
public sealed record UnplaceSignupsCommand(IReadOnlyList<Guid>? Ids);
