using SipatOnline.BuildingBlocks.Application;

namespace SipatOnline.Engagement.Application.Help;

/// <summary>A page of a list, and whether there is more after it.</summary>
public sealed record HelpRows(IReadOnlyList<HelpRow> Items, bool More);
