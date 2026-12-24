namespace SipatOnline.BuildingBlocks.Domain;

/// <summary>Text cut to fit where it is kept.</summary>
public static class FittingText
{
    /// <summary>The text up to this length, never ending in the middle of a character that takes two (an emoji): half of one is not text.</summary>
    public static string UpTo(this string text, int length) =>
        text.Length <= length ? text : text[..(length > 0 && char.IsHighSurrogate(text[length - 1]) ? length - 1 : length)];
}
