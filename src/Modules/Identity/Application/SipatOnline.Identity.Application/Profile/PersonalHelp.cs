namespace SipatOnline.Identity.Application.Profile;

/// <summary>What the person wrote asking for help, or answering who asked.</summary>
public sealed record PersonalHelp(DateTimeOffset EnviadoEm, string Assunto, string Texto);
