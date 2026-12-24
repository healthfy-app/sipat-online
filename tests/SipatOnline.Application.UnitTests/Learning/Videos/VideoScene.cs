using SipatOnline.Application.UnitTests.Learning.Fakes;
using SipatOnline.Application.UnitTests.Learning.Fakes.Videos;
using SipatOnline.Application.UnitTests.Tenancy.Fakes;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.Learning.Application.Catalog;
using SipatOnline.Learning.Application.Videos;
using SipatOnline.Learning.Application.Videos.Uploads;
using SipatOnline.Learning.Domain.Catalog;

namespace SipatOnline.Application.UnitTests.Learning.Videos;

/// <summary>The library of videos and what is around it, with a journal of what happened in which order.</summary>
internal sealed class VideoScene
{
    public static readonly DateTimeOffset Now = new(2026, 12, 23, 12, 0, 0, TimeSpan.Zero);

    /// <param name="company">The company the request runs in; none for the operation.</param>
    public VideoScene(Guid? company = null, bool converts = false)
    {
        Actor = new FakeCurrentActor(company is null ? PlatformRoles.PlatformOperator : PlatformRoles.ClientAdmin, Guid.NewGuid().ToString("D"));
        Tenant = new FakeTenantContext(company);
        Audit = new FakeAuditTrail(Journal);
        UnitOfWork = new FakeUnitOfWork(Journal);
        Library = new FakeVideoLibrary(Journal);
        Grids = new FakeGrids(Journal);
        Bucket = new FakeVideoBucket(Journal);
        Conversion = new FakeVideoConversion(Journal, converts);
        Storage = new FakeVideoStorage(journal: Journal);
        Pictures = new FakeVideoPictures(Journal);
        Access = new CatalogAccess(Tenant, Actor, Grant, Lines, Clock);
    }

    public List<string> Journal { get; } = [];

    public FakeCurrentActor Actor { get; }

    public FakeTenantContext Tenant { get; }

    public FixedClock Clock { get; } = new(Now);

    public CatalogAccessGrant Grant { get; } = new();

    public FakeAuditTrail Audit { get; }

    public FakeUnitOfWork UnitOfWork { get; }

    public CatalogAccess Access { get; }

    public AuditLines Lines => new(Actor, Tenant, Clock);

    public FakeVideoLibrary Library { get; set; }

    public FakeGrids Grids { get; }

    public FakeVideoBucket Bucket { get; set; }

    public FakeVideoConversion Conversion { get; }

    public FakeVideoStorage Storage { get; set; }

    public FakeVideoPictures Pictures { get; }

    /// <summary>The room of the company a video is sent for.</summary>
    public FakeCompanyVideoAccounts Accounts { get; init; } = new();

    public PlatformCourse? Course { get; set; }

    public VideoLinkOptions Links { get; } = new();

    public VideoAcceptance Acceptance => new(Access, Course is null ? new FakeCourseReads() : new FakeCourseReads(Course));

    public NewVideos NewVideos => new(Access, Library, Grids, Conversion, Accounts, Changes);

    public ChunkedUploads Chunked => new(Access, Bucket);

    public ChangeableVideos Changeable => new(Access, Library, Changes);

    public AuditedChange Changes => new(UnitOfWork, Audit);

    public static PlatformCourseVideo Video(PlatformVideoStatus status = PlatformVideoStatus.Ready, Guid? owner = null) =>
        new(Guid.NewGuid(), "Ergonomia", "video/mp4", 1_000, 60_000, Now, [], Status: status, OwnerTenantId: owner);

    /// <summary>A video kept in the library before anything happens.</summary>
    public PlatformCourseVideo Keep(PlatformCourseVideo video)
    {
        Library.Videos[video.Id] = video;
        return video;
    }
}
