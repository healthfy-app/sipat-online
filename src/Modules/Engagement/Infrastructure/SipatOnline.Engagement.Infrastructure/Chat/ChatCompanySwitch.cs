using SipatOnline.Engagement.Infrastructure.Help;
using SipatOnline.Engagement.Infrastructure.Comments;
using SipatOnline.Infrastructure.Chat;
using SipatOnline.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Infrastructure.Comments;
using SipatOnline.Infrastructure.Help;

namespace SipatOnline.Engagement.Infrastructure.Chat;

/// <summary>
/// <paramref name="InPlan"/>: the company's plan has the chat's groups; without it their switch does nothing.
/// <paramref name="Help"/>: its people may ask the administration for help, which no plan decides.
/// </summary>
public sealed record ChatCompanySwitch(Guid Id, string Name, string Plan, bool InPlan, bool Enabled, bool Help, IReadOnlyList<ChatUnitSwitch> Units);
