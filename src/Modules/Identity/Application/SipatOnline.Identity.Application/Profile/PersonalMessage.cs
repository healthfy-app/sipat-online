namespace SipatOnline.Identity.Application.Profile;

/// <summary>Something the person wrote in the chat.</summary>
public sealed record PersonalMessage(DateTimeOffset EnviadaEm, string Texto, bool Removida);
