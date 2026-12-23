using SipatOnline.Application.UnitTests.Learning.Catalog;
using SipatOnline.Application.UnitTests.Learning.Fakes;
using SipatOnline.Application.UnitTests.Users;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Application.Plans;
using SipatOnline.Learning.Application.CompanyGames;

namespace SipatOnline.Application.UnitTests.Learning.CompanyGames;

/// <summary>A company that makes its own games: on the plan that has them, and asked by its administrator, unless said otherwise.</summary>
internal sealed class CompanyGameScene
{
    public CompanyGameScene() => Catalog = new CatalogScene(Company);

    public Guid Company { get; } = Guid.NewGuid();

    public CompanyPlan Plan { get; init; } = CompanyPlan.Diamante;

    public CompanyReach Reach { get; init; } = CompanyReach.Administrator;

    public CatalogScene Catalog { get; }

    public FakeCompanyTrainings Trainings { get; } = new();

    public CompanyGameDoor Door => new(Catalog.Access, new FakeCompanyPlans(Plan), new FakeCompanyReach(Reach), Catalog.Games, Trainings, Catalog.Grant);

    /// <summary>One of the units, which a coordinator has.</summary>
    public static CompanyReach Coordinator { get; } = CompanyReach.Coordinator([Guid.NewGuid()]);
}
