using SipatOnline.Tenancy.Application.Letters;

namespace SipatOnline.Tenancy.Endpoints.Letters;

/// <summary>Where a WhatsApp conversation opens, and the last letter to each company.</summary>
internal sealed record LetterBookAnswer(string ChatAddress, IEnumerable<LastLetterAnswer> Last)
{
    public static LetterBookAnswer Of(LetterBook book) => new(book.ChatAddress, book.Last.Select(LastLetterAnswer.Of));
}
