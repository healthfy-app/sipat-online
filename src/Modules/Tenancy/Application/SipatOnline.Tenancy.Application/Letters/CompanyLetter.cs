using SipatOnline.Tenancy.Application.Mail;

namespace SipatOnline.Tenancy.Application.Letters;

/// <summary>
/// What the operation wrote to a company of its map, a client or one it wants as a client: to whom, by which channel,
/// the words and which operator wrote them.
/// </summary>
public sealed record CompanyLetter(
    Guid Id,
    DateTimeOffset WrittenAt,
    string WrittenBy,
    Guid CompanyId,
    string CompanyName,
    bool IsClient,
    LetterChannel Channel,
    string To,
    string Subject,
    string Text,
    MailLook Look);
