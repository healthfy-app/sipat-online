using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Engagement.Application.Chat;

/// <summary>
/// <paramref name="InPlan"/>: the company's plan has the chat's groups; without it their switch does nothing.
/// <paramref name="Help"/>: its people may ask the administration for help, which no plan decides.
/// </summary>
public sealed record ChatCompanySwitch(Guid Id, string Name, string Plan, bool InPlan, bool Enabled, bool Help, IReadOnlyList<ChatUnitSwitch> Units);
