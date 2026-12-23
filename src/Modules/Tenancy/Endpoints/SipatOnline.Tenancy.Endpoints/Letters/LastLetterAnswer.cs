using SipatOnline.Tenancy.Application.Letters;

namespace SipatOnline.Tenancy.Endpoints.Letters;

/// <summary>The last time the operation wrote to a company, the channel by its name in small letters.</summary>
internal sealed record LastLetterAnswer(Guid CompanyId, DateTimeOffset WrittenAt, string Channel, string To)
{
    public static LastLetterAnswer Of(LastLetter letter) => new(letter.CompanyId, letter.WrittenAt, letter.Channel.ToString().ToLowerInvariant(), letter.To);
}
