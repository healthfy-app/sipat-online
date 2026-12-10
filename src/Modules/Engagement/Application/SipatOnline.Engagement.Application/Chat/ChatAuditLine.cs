using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Engagement.Application.Chat;

public sealed record ChatAuditLine(DateTimeOffset At, string Action, string Actor, string Subject);
