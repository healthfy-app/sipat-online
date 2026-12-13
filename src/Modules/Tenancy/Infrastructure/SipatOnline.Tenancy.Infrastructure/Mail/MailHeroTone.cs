using SipatOnline.Tenancy.Application.Mail;

namespace SipatOnline.Tenancy.Infrastructure.Mail;

/// <summary>The colours of the opening of an e-mail, for each look.</summary>
internal sealed record MailHeroTone(
    string Band, string Name, string Eyebrow, string Title, string Accent, string Text, string Muted, string Link,
    string Button, string ButtonText, string Box, string BoxLine)
{
    private static readonly MailHeroTone Gray = new(
        Band: MailPalette.Gray, Name: MailPalette.Brand, Eyebrow: MailPalette.Muted, Title: MailPalette.Ink, Accent: MailPalette.Brand,
        Text: MailPalette.InkSoft, Muted: MailPalette.Muted, Link: MailPalette.Brand,
        Button: MailPalette.Brand, ButtonText: MailPalette.Surface, Box: MailPalette.Canvas, BoxLine: MailPalette.GrayLine);

    private static readonly MailHeroTone Forest = new(
        Band: MailPalette.Forest, Name: MailPalette.Surface, Eyebrow: MailPalette.Mint, Title: MailPalette.Surface, Accent: MailPalette.Signal,
        Text: MailPalette.OnForest, Muted: MailPalette.OnForestMuted, Link: MailPalette.Mint,
        Button: MailPalette.Signal, ButtonText: MailPalette.Forest, Box: MailPalette.ForestBox, BoxLine: MailPalette.ForestLine);

    public static MailHeroTone Of(MailLook look) => look == MailLook.Forest ? Forest : Gray;
}
