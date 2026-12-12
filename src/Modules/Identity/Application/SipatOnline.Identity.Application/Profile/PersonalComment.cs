namespace SipatOnline.Identity.Application.Profile;

/// <summary>Something the person wrote under a video.</summary>
public sealed record PersonalComment(DateTimeOffset EnviadoEm, string Video, string Texto, bool Removido);
