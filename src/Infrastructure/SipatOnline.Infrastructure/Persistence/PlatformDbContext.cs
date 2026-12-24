using Microsoft.AspNetCore.DataProtection.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.Infrastructure.Auditing;
using SipatOnline.Infrastructure.Persistence.Engagement.Chat;
using SipatOnline.Infrastructure.Persistence.Engagement.Comments;
using SipatOnline.Infrastructure.Persistence.Engagement.Help;
using SipatOnline.Infrastructure.Persistence.Identity;
using SipatOnline.Infrastructure.Persistence.Identity.Profile;
using SipatOnline.Infrastructure.Persistence.Identity.Signup;
using SipatOnline.Infrastructure.Persistence.Learning.Audiences;
using SipatOnline.Infrastructure.Persistence.Learning.Catalog;
using SipatOnline.Infrastructure.Persistence.Learning.Certificates;
using SipatOnline.Infrastructure.Persistence.Learning.Distribution;
using SipatOnline.Infrastructure.Persistence.Learning.Draws;
using SipatOnline.Infrastructure.Persistence.Learning.Games;
using SipatOnline.Infrastructure.Persistence.Learning.Participation;
using SipatOnline.Infrastructure.Persistence.Learning.Videos;
using SipatOnline.Infrastructure.Persistence.Sipats;
using SipatOnline.Infrastructure.Persistence.Tenancy;

namespace SipatOnline.Infrastructure.Persistence;

public sealed class PlatformDbContext(
    DbContextOptions<PlatformDbContext> options,
    ITenantContext? tenantContext = null)
    : IdentityDbContext<PlatformIdentityUser, IdentityRole<Guid>, Guid>(options), IDataProtectionKeyContext
{
    /// <summary>
    /// The company of the request, read by the global company filter (<see cref="CompanyFilter"/>) at each query. Null
    /// for the operation and the work in the background, which see every company.
    /// </summary>
    internal Guid? CurrentCompanyId => readingAcross > 0 ? null : tenantContext?.CurrentTenantId?.Value;

    private int readingAcross;

    /// <summary>
    /// Every query of this context reads every company while the returned scope lasts, as the operation's do: for a page of
    /// many companies that keeps to its companies by hand (<see cref="CompanyFilter.InScope{T}"/>), where a partner's
    /// request would otherwise read only the partner's own rows. In the closed list of CompanyFilterExceptionsTests.
    /// </summary>
    public IDisposable AcrossCompanies()
    {
        readingAcross++;
        return new ReadingAcross(this);
    }

    private sealed class ReadingAcross(PlatformDbContext context) : IDisposable
    {
        private bool done;

        public void Dispose()
        {
            if (done) return;
            done = true;
            context.readingAcross--;
        }
    }

    public DbSet<DataProtectionKey> DataProtectionKeys => Set<DataProtectionKey>();

    public DbSet<LoginAttemptWindowEntity> LoginAttemptWindows => Set<LoginAttemptWindowEntity>();

    public DbSet<CompanyUnitEntity> CompanyUnits => Set<CompanyUnitEntity>();

    public DbSet<CompanySectorEntity> CompanySectors => Set<CompanySectorEntity>();

    public DbSet<CompanyUnitSectorEntity> CompanyUnitSectors => Set<CompanyUnitSectorEntity>();

    public DbSet<UnitCoordinatorEntity> UnitCoordinators => Set<UnitCoordinatorEntity>();

    public DbSet<CompanyProfileRulesEntity> CompanyProfileRules => Set<CompanyProfileRulesEntity>();

    public DbSet<TenantEntity> Tenants => Set<TenantEntity>();

    public DbSet<AuditEntryEntity> AuditEntries => Set<AuditEntryEntity>();

    public DbSet<SipatEventEntity> SipatEvents => Set<SipatEventEntity>();

    public DbSet<SipatEventTargetEntity> SipatEventTargets => Set<SipatEventTargetEntity>();

    public DbSet<LearningTrackEntity> LearningTracks => Set<LearningTrackEntity>();

    public DbSet<LearningTrackRevisionEntity> LearningTrackRevisions => Set<LearningTrackRevisionEntity>();

    public DbSet<LearningLessonEntity> LearningLessons => Set<LearningLessonEntity>();

    public DbSet<LearningAssignmentEntity> LearningAssignments => Set<LearningAssignmentEntity>();

    public DbSet<LearningProgressEntity> LearningProgress => Set<LearningProgressEntity>();

    public DbSet<PlaybackGrantEntity> PlaybackGrants => Set<PlaybackGrantEntity>();

    public DbSet<PlaybackQualitySessionEntity> PlaybackQualitySessions => Set<PlaybackQualitySessionEntity>();

    public DbSet<PlatformCourseEntity> PlatformCourses => Set<PlatformCourseEntity>();

    public DbSet<CourseCategoryEntity> CourseCategories => Set<CourseCategoryEntity>();

    public DbSet<PlatformCourseVideoEntity> PlatformCourseVideos => Set<PlatformCourseVideoEntity>();

    public DbSet<VideoConversionJobEntity> VideoConversionJobs => Set<VideoConversionJobEntity>();

    public DbSet<PlatformCourseVideoLinkEntity> PlatformCourseVideoLinks => Set<PlatformCourseVideoLinkEntity>();

    public DbSet<PlatformCourseLessonEntity> PlatformCourseLessons => Set<PlatformCourseLessonEntity>();
    public DbSet<PlatformCourseCoverEntity> PlatformCourseCovers => Set<PlatformCourseCoverEntity>();
    public DbSet<PlatformVideoThumbnailEntity> PlatformVideoThumbnails => Set<PlatformVideoThumbnailEntity>();
    public DbSet<PlatformVideoCaptionEntity> PlatformVideoCaptions => Set<PlatformVideoCaptionEntity>();
    public DbSet<CaptionQueueStateEntity> CaptionQueueStates => Set<CaptionQueueStateEntity>();
    public DbSet<PlatformVideoDubEntity> PlatformVideoDubs => Set<PlatformVideoDubEntity>();
    public DbSet<GameModuleEntity> GameModules => Set<GameModuleEntity>();
    public DbSet<SipatProgramEntity> SipatPrograms => Set<SipatProgramEntity>();


    public DbSet<PlanSubjectExclusionEntity> PlanSubjectExclusions => Set<PlanSubjectExclusionEntity>();
    public DbSet<CompanySubjectEntity> CompanySubjects => Set<CompanySubjectEntity>();
    public DbSet<CompanyVideoEntity> CompanyVideos => Set<CompanyVideoEntity>();
    public DbSet<CompanyVideoUploadEntity> CompanyVideoUploads => Set<CompanyVideoUploadEntity>();
    public DbSet<VideoSubjectEntity> VideoSubjects => Set<VideoSubjectEntity>();
    public DbSet<VideoSubjectLinkEntity> VideoSubjectLinks => Set<VideoSubjectLinkEntity>();
    public DbSet<GameSubjectLinkEntity> GameSubjectLinks => Set<GameSubjectLinkEntity>();
    public DbSet<GameImageEntity> GameImages => Set<GameImageEntity>();
    public DbSet<PlatformCourseModuleLinkEntity> PlatformCourseModuleLinks => Set<PlatformCourseModuleLinkEntity>();
    public DbSet<PlatformVideoCheckpointEntity> PlatformVideoCheckpoints => Set<PlatformVideoCheckpointEntity>();
    public DbSet<LearningContentSnapshotEntity> LearningContentSnapshots => Set<LearningContentSnapshotEntity>();
    public DbSet<LearningActivityOutcomeEntity> LearningActivityOutcomes => Set<LearningActivityOutcomeEntity>();
    public DbSet<GameQuestionAnswerEntity> GameQuestionAnswers => Set<GameQuestionAnswerEntity>();
    public DbSet<ParticipationCertificateEntity> ParticipationCertificates => Set<ParticipationCertificateEntity>();
    public DbSet<CertificateTemplateEntity> CertificateTemplates => Set<CertificateTemplateEntity>();
    public DbSet<ChatMessageEntity> ChatMessages => Set<ChatMessageEntity>();
    public DbSet<ChatReportEntity> ChatReports => Set<ChatReportEntity>();
    public DbSet<ChatExportEntity> ChatExports => Set<ChatExportEntity>();
    public DbSet<ChatMuteEntity> ChatMutes => Set<ChatMuteEntity>();
    public DbSet<ChatAcceptanceEntity> ChatAcceptances => Set<ChatAcceptanceEntity>();
    public DbSet<ChatReadEntity> ChatReads => Set<ChatReadEntity>();
    public DbSet<ChatBlockedWordEntity> ChatBlockedWords => Set<ChatBlockedWordEntity>();
    public DbSet<VideoCommentEntity> VideoComments => Set<VideoCommentEntity>();
    public DbSet<VideoCommentReportEntity> VideoCommentReports => Set<VideoCommentReportEntity>();
    public DbSet<VideoLikeEntity> VideoLikes => Set<VideoLikeEntity>();
    public DbSet<CommentLikeEntity> CommentLikes => Set<CommentLikeEntity>();
    public DbSet<HelpRequestEntity> HelpRequests => Set<HelpRequestEntity>();
    public DbSet<HelpMessageEntity> HelpMessages => Set<HelpMessageEntity>();
    public DbSet<HelpArticleEntity> HelpArticles => Set<HelpArticleEntity>();
    public DbSet<UserPictureEntity> UserPictures => Set<UserPictureEntity>();
    public DbSet<UserAvatarEntity> UserAvatars => Set<UserAvatarEntity>();
    public DbSet<SignupLinkEntity> SignupLinks => Set<SignupLinkEntity>();
    public DbSet<SignupRequestEntity> SignupRequests => Set<SignupRequestEntity>();
    public DbSet<SignupRosterEntity> SignupRoster => Set<SignupRosterEntity>();
    public DbSet<QuoteRequestEntity> QuoteRequests => Set<QuoteRequestEntity>();

    public DbSet<CompanyAccessChangeEntity> CompanyAccessChanges => Set<CompanyAccessChangeEntity>();
    public DbSet<CompanyLetterEntity> CompanyLetters => Set<CompanyLetterEntity>();
    public DbSet<MarketCompanyEntity> MarketCompanies => Set<MarketCompanyEntity>();
    public DbSet<SiteOrderEntity> SiteOrders => Set<SiteOrderEntity>();
    public DbSet<DirectSaleEntity> DirectSales => Set<DirectSaleEntity>();

    public DbSet<PaymentAccountEntity> PaymentAccounts => Set<PaymentAccountEntity>();
    public DbSet<SiteMailEntity> SiteMails => Set<SiteMailEntity>();

    public DbSet<PrizeDrawEntity> PrizeDraws => Set<PrizeDrawEntity>();
    public DbSet<PrizeDrawEntryEntity> PrizeDrawEntries => Set<PrizeDrawEntryEntity>();
    public DbSet<PrizeDrawPickEntity> PrizeDrawPicks => Set<PrizeDrawPickEntity>();
    public DbSet<PrizeDrawPhotoEntity> PrizeDrawPhotos => Set<PrizeDrawPhotoEntity>();

    /// <summary>
    /// The tables of a course, a video or a game (lessons, links, captions, checkpoints) have no company column: they are
    /// reached through their parent, which the company filter covers (CompanyFilterTests lists them), so EF's warning
    /// about a required parent with a filter is expected.
    /// </summary>
    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder) =>
        optionsBuilder.ConfigureWarnings(warnings =>
            warnings.Ignore(Microsoft.EntityFrameworkCore.Diagnostics.CoreEventId.PossibleIncorrectRequiredNavigationWithQueryFilterInteractionWarning));

    protected override void OnModelCreating(ModelBuilder builder)
    {
        builder.HasDefaultSchema("identity");
        base.OnModelCreating(builder);
        builder.ApplyConfigurationsFromAssembly(typeof(PlatformDbContext).Assembly);
        CompanyFilter.Apply(builder, this);
    }
}
