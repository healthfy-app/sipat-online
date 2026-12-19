namespace SipatOnline.Tenancy.Application.Mail;

/// <summary>What the e-mail of a forgotten password needs: who it is for, of which company, and the link that opens once.</summary>
/// <param name="Minutes">How long the link lasts.</param>
public sealed record PasswordResetTicket(string Email, string Name, string Company, string Link, int Minutes);
