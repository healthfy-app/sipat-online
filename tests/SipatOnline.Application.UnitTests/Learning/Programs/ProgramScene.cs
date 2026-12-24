using SipatOnline.Application.UnitTests.Learning.Catalog;
using SipatOnline.Application.UnitTests.Learning.Fakes;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Programs;
using SipatOnline.Learning.Application.Programs.Launching;
using SipatOnline.Sipats.Application.Window;

namespace SipatOnline.Application.UnitTests.Learning.Programs;

/// <summary>What reads and changes the days of a company's trainings, over a catalog.</summary>
internal sealed class ProgramScene(CatalogScene catalog, JournaledTrainings trainings, FakeProgramContents contents)
{
    public bool HasGames { get; init; } = true;

    /// <summary>The company's time of use; none said, it has no end.</summary>
    public CompanyAccess? Term { get; init; }

    public FakeProgramDelivery Delivery { get; } = new(catalog.Journal);

    public ProgramAccess Access => new(catalog.Tenant, trainings, new TrainingWindow(new FakeCompanyAccess(Term), catalog.Actor, catalog.Clock));

    public DayBoard Board => new(catalog.Grids, catalog.ModelStops);

    public ProgramRules Rules
    {
        get
        {
            var plan = new FakeProgramPlan { HasGames = HasGames };
            return new ProgramRules(plan, catalog.DayRules, catalog.Library, new BlockedVideos(plan, new FakeProgramQueries(), catalog.Tenant), catalog.Games);
        }
    }

    public ProgramChange Change => new(catalog.Changes, catalog.Lines, trainings);

    public ProgramReading Reading => new(Access, Board, Rules);

    public ProgramSaving Saving => new(Access, Rules, trainings, contents, Board, Change);

    public ProgramLaunching Launching => new(Access, Board, Rules, contents, new ProgramRelease(trainings, Change, Delivery));
}
