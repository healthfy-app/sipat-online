using SipatOnline.BuildingBlocks.Application;

namespace SipatOnline.Engagement.Application.Help;

/// <summary>Who reads a request, and from where: it decides what of it they see.</summary>
public sealed record HelpReader(Guid User, bool Asking, bool CanAnswer, bool Operation, bool SeesTies);
