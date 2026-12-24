using SipatOnline.Tenancy.Domain.Letters;

namespace SipatOnline.Tenancy.Application.Mail;

/// <summary>
/// What an e-mail says, before it has a form. The page and the plain text are both written from it, so they never differ,
/// and it has no picture: a mail program that blocks pictures shows it whole.
/// </summary>
public sealed record MailContent(string Preview, string Eyebrow, string Title, string TitleAccent, IReadOnlyList<string> Opening)
{
    /// <summary>The one thing to do, as a button and as an address to copy.</summary>
    public MailAction? Action { get; init; }

    public string? StepsTitle { get; init; }

    public IReadOnlyList<MailStep> Steps { get; init; } = [];

    public string? FactsTitle { get; init; }

    public IReadOnlyList<MailFact> Facts { get; init; } = [];

    /// <summary>The last lines, after everything else.</summary>
    public IReadOnlyList<string> Closing { get; init; } = [];

    public MailLook Look { get; init; } = MailLook.Gray;

    /// <summary>Why the e-mail came, at its foot. One that says nothing else is about an order or a quote made on the site.</summary>
    public string Why { get; init; } = SiteMailWords.Automatic;
}
