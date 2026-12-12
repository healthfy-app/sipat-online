namespace SipatOnline.Engagement.Application.Chat.Platform;

public sealed record ExportChatCommand(Guid CompanyId, ChatExportRequest Request);
