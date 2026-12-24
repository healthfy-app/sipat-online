using System.Globalization;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Engagement.Domain.Chat;

namespace SipatOnline.Engagement.Application.Chat;

/// <summary>What a line of the chat in the history is about. What a message said never goes there.</summary>
public static class ChatAuditSubjects
{
    private const string Group = "chat-group";

    public static AuditRecord OnMessage(this AuditLines lines, string action, long messageId) =>
        lines.Here(action, "chat-message", messageId.ToString(CultureInfo.InvariantCulture));

    public static AuditRecord OnGroup(this AuditLines lines, string action, ChatPlace place) => lines.Here(action, Group, ChatGroups.Key(place.Unit));

    /// <summary>The group of a unit, changed by the operation from outside the company.</summary>
    public static AuditRecord OnUnit(this AuditLines lines, string action, Guid company, Guid unit) => lines.In(new TenantId(company), action, Group, unit);

    /// <summary>The blocked words, which are of no company: how many the change touched.</summary>
    public static AuditRecord OnWords(this AuditLines lines, string action, int words) =>
        lines.In(null, action, "chat-words", words.ToString(CultureInfo.InvariantCulture));

    public static AuditRecord OnExport(this AuditLines lines, string action, Guid company, Guid export) =>
        lines.In(new TenantId(company), action, "chat-export", export);

    /// <summary>The messages of a stretch of days, and how many they were.</summary>
    public static AuditRecord OnPeriod(this AuditLines lines, string action, Guid company, ChatPeriod period, int messages) =>
        lines.In(new TenantId(company), action, "chat-messages",
            string.Create(CultureInfo.InvariantCulture, $"{period.From:yyyy-MM-dd} a {period.To:yyyy-MM-dd}: {messages}"));
}
