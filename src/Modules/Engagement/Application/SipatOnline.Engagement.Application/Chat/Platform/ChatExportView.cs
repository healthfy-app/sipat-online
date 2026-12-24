using SipatOnline.Engagement.Domain.Text;

namespace SipatOnline.Engagement.Application.Chat.Platform;

/// <summary>An export as the operation reads it back.</summary>
public static class ChatExportView
{

    /// <param name="exporter">The name of who made it; null when the account is gone.</param>
    public static ChatExportLine Of(ChatExportRecord record, string? exporter) =>
        new(record.From, record.To, record.RequestedBy, record.Reason, record.MessageCount, record.Sha256, exporter ?? SpeakerNames.GoneOperator, record.ExportedAt);
}
