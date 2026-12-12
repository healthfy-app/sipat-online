namespace SipatOnline.Engagement.Application.Chat.Platform;

/// <summary>What is kept of each export: who asked, why, how much, and the file's code.</summary>
public sealed record ChatExportRecord(Guid Id, Guid CompanyId, Guid? Unit, bool AllGroups, DateOnly From, DateOnly To, string RequestedBy, string Reason,
    int MessageCount, string Sha256, Guid ExportedBy, DateTimeOffset ExportedAt);
