namespace SipatOnline.Tenancy.Application.Letters;

/// <summary>What the screen needs to write to the companies: where a WhatsApp conversation opens and the last letter to each one.</summary>
public sealed record LetterBook(string ChatAddress, IReadOnlyList<LastLetter> Last);
