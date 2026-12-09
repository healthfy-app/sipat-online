using SipatOnline.Engagement.Infrastructure.Comments;
using SipatOnline.Engagement.Infrastructure.Chat;
using SipatOnline.Infrastructure.Help;
using SipatOnline.Infrastructure.Comments;
using SipatOnline.Infrastructure;
using System.Globalization;
using Microsoft.EntityFrameworkCore;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Infrastructure.Chat;
using SipatOnline.Infrastructure.Identity;
using SipatOnline.Infrastructure.Profile;

namespace SipatOnline.Engagement.Infrastructure.Help;

/// <summary>How what is written in the help is cut to fit: the excerpt of a request, a line of context.</summary>
public static class HelpWords
{
    public static string ExcerptOf(string body)
    {
        var line = string.Join(' ', body.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
        return line.Length <= HelpStorage.ExcerptLength ? line : $"{Cut(line, HelpStorage.ExcerptLength - 1).TrimEnd()}…";
    }

    public static string? Line(string? text)
    {
        if (text is null or { Length: > HelpStorage.ContextLength * 10 }) return null;
        var line = string.Join(' ', ChatTextGuard.Clean(text).Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
        return line.Length == 0 ? null : Cut(line, HelpStorage.ContextLength);
    }

    /// <summary>Never in the middle of a character that takes two.</summary>
    private static string Cut(string text, int length) =>
        text.Length <= length ? text : text[..(char.IsHighSurrogate(text[length - 1]) ? length - 1 : length)];
}
