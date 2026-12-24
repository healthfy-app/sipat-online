using SipatOnline.Application.UnitTests.Learning.Fakes;
using SipatOnline.Application.UnitTests.Learning.Fakes.Videos;
using SipatOnline.Application.UnitTests.Learning.Videos;
using SipatOnline.Application.UnitTests.Users;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.BuildingBlocks.Domain.Plans;
using SipatOnline.Learning.Application.CompanyVideos.Uploads;

namespace SipatOnline.Application.UnitTests.Learning.CompanyVideos;

/// <summary>A company that sends its own videos: on the plan that has them, with the terms accepted and room to spare, unless said otherwise.</summary>
internal sealed class CompanyVideoScene
{
    public CompanyVideoScene()
        : this(Guid.NewGuid())
    {
    }

    public CompanyVideoScene(Guid? company, FakeCompanyVideoAccounts? accounts = null)
    {
        Company = company;
        Accounts = accounts ?? new FakeCompanyVideoAccounts();
        Library = new VideoScene(company ?? Guid.Empty) { Accounts = Accounts };
    }

    public Guid? Company { get; }

    public CompanyPlan Plan { get; init; } = CompanyPlan.Diamante;

    public CompanyReach Reach { get; init; } = CompanyReach.Administrator;

    public FakeCompanyVideoAccounts Accounts { get; }

    public FakeCompanyVideoUploads Opened { get; } = new();

    /// <summary>The library the videos join; the request runs in the company.</summary>
    public VideoScene Library { get; }

    public CompanyVideoUploads Uploads => new(Opened, Library.Clock);

    public CompanyVideoSending Sending =>
        new(new Tenancy.Fakes.FakeTenantContext(Company), new FakeCompanyPlans(Plan), new FakeCompanyReach(Reach), Accounts, Uploads, Library.Grant);
}
