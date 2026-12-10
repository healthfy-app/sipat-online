using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Engagement.Application.Chat;

public sealed record ChatExportFile(byte[] Data, string Name, string Sha256);
