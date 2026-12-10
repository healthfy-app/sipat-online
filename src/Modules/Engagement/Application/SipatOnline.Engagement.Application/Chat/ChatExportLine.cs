using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Engagement.Application.Chat;

public sealed record ChatExportLine(DateOnly From, DateOnly To, string RequestedBy, string Reason, int Messages, string Sha256, string ExportedBy, DateTimeOffset ExportedAt);
