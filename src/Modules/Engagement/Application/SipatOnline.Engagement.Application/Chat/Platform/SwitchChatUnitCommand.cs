namespace SipatOnline.Engagement.Application.Chat.Platform;

public sealed record SwitchChatUnitCommand(Guid CompanyId, Guid UnitId, bool Enabled);
