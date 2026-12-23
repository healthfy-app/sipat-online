using SipatOnline.Application.UnitTests.Learning.Catalog;
using SipatOnline.Application.UnitTests.Learning.Fakes;
using SipatOnline.Application.UnitTests.Tenancy.Fakes;
using SipatOnline.BuildingBlocks.Application.Plans;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.CompanyTrainings;
using SipatOnline.Learning.Application.Programs;
using SipatOnline.Learning.Domain.Catalog;
using SipatOnline.Sipats.Application.Window;

namespace SipatOnline.Application.UnitTests.Learning.CompanyTrainings;

/// <summary>A company with a training of its own open in the video editor: on the plan that has everything, and with no term, unless said otherwise.</summary>
internal sealed class CompanyTrainingScene
{
    public CompanyTrainingScene()
    {
        Catalog = new CatalogScene(Company);
        Video = Catalog.Video();
        Course = Catalog.Course(PlatformCourseStatus.Published, Company, Video);
        Trainings.ByContent[Course.Id] = Training = new CompanyTraining(
            Guid.NewGuid(), Company, "SIPAT 2026", "Published", Catalog.Clock.GetUtcNow().AddDays(5), Own: true);
    }

    public Guid Company { get; } = Guid.NewGuid();

    public CompanyPlan Plan { get; init; } = CompanyPlan.Diamante;

    /// <summary>Who asks, when it is not an administrator of the company.</summary>
    public FakeCurrentActor? Asking { get; init; }

    /// <summary>The company's time of use.</summary>
    public CompanyAccess Term { get; init; } = CompanyAccess.Open;

    public CatalogScene Catalog { get; }

    public PlatformCourseVideo Video { get; }

    public PlatformCourse Course { get; }

    public CompanyTraining Training { get; }

    public FakeCompanyTrainings Trainings { get; } = new();

    /// <summary>The videos the company cannot use.</summary>
    public HashSet<Guid> Kept { get; } = [];

    public BlockedVideos Blocked => new(new FakeProgramPlan([.. Kept]), new FakeProgramQueries(), Catalog.Tenant);

    public CompanyTrainingDoor Door
    {
        get
        {
            var actor = Asking ?? Catalog.Actor;
            return new(Catalog.Tenant, actor, new FakeCompanyPlans(Plan), Trainings,
                new TrainingWindow(new FakeCompanyAccess(Term), actor, Catalog.Clock), Catalog.Grant);
        }
    }

    /// <summary>The same training, changed.</summary>
    public void Now(Func<CompanyTraining, CompanyTraining> change) => Trainings.ByContent[Course.Id] = change(Training);
}
