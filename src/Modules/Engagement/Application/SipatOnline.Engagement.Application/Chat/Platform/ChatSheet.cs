namespace SipatOnline.Engagement.Application.Chat.Platform;

/// <summary>A sheet of text: its name, the width of each column, and its rows (the first one is the header).</summary>
public sealed record ChatSheet(string Name, int[] Widths, IReadOnlyList<string[]> Rows);
