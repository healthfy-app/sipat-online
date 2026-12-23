using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Application.Plans;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Catalog;
using SipatOnline.Learning.Domain.Catalog;
using SipatOnline.Learning.Domain.Games;
using SipatOnline.Learning.Domain.Programs;

namespace SipatOnline.Learning.Application.Captions;

/// <summary>
/// The state the panels show: the one that is kept, "None" while there is nothing, and "Running" while the queue is making
/// it (the queue does not write that down: it would be left behind if the API stopped).
/// </summary>
public static class ShownStatus
{
    public const string None = "None";

    public const string Running = "Running";

    public static string Of(string? kept, bool running) => running ? Running : kept ?? None;
}
