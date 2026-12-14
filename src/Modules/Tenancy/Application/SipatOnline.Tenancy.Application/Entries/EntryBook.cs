namespace SipatOnline.Tenancy.Application.Entries;

/// <summary>What the operation's screen needs: where a WhatsApp conversation with a buyer opens, and the lines, the newest first.</summary>
public sealed record EntryBook(string ChatAddress, IReadOnlyList<EntryLine> Lines);
