namespace SipatOnline.Engagement.Application.Chat.Platform;

/// <summary>An export as the operation reads it back.</summary>
public static class ChatExportView
{
    /// <summary>Only the operation exports: one made from an account that is gone is still the operation's.</summary>
    private const string Operation = "Operação";

    /// <param name="exporter">The name of who made it; null when the account is gone.</param>
    public static ChatExportLine Of(ChatExportRecord record, string? exporter) =>
        new(record.From, record.To, record.RequestedBy, record.Reason, record.MessageCount, record.Sha256, exporter ?? Operation, record.ExportedAt);
}
