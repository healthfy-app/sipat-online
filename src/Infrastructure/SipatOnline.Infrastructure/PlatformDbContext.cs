using Microsoft.AspNetCore.DataProtection.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.Infrastructure.Auditing;
using SipatOnline.Infrastructure.Identity;
using SipatOnline.Infrastructure.Learning;
using SipatOnline.Infrastructure.Tenancy;
using SipatOnline.Infrastructure.Sipats;

namespace SipatOnline.Infrastructure;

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


    public DbSet<SipatOnline.Infrastructure.Tenancy.PlanSubjectExclusionEntity> PlanSubjectExclusions => Set<SipatOnline.Infrastructure.Tenancy.PlanSubjectExclusionEntity>();
    public DbSet<SipatOnline.Infrastructure.Tenancy.CompanySubjectEntity> CompanySubjects => Set<SipatOnline.Infrastructure.Tenancy.CompanySubjectEntity>();
    public DbSet<SipatOnline.Infrastructure.Tenancy.CompanyVideoEntity> CompanyVideos => Set<SipatOnline.Infrastructure.Tenancy.CompanyVideoEntity>();
    public DbSet<SipatOnline.Infrastructure.Tenancy.CompanyVideoUploadEntity> CompanyVideoUploads => Set<SipatOnline.Infrastructure.Tenancy.CompanyVideoUploadEntity>();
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
    public DbSet<SipatOnline.Infrastructure.Chat.ChatMessageEntity> ChatMessages => Set<SipatOnline.Infrastructure.Chat.ChatMessageEntity>();
    public DbSet<SipatOnline.Infrastructure.Chat.ChatReportEntity> ChatReports => Set<SipatOnline.Infrastructure.Chat.ChatReportEntity>();
    public DbSet<SipatOnline.Infrastructure.Chat.ChatExportEntity> ChatExports => Set<SipatOnline.Infrastructure.Chat.ChatExportEntity>();
    public DbSet<SipatOnline.Infrastructure.Chat.ChatMuteEntity> ChatMutes => Set<SipatOnline.Infrastructure.Chat.ChatMuteEntity>();
    public DbSet<SipatOnline.Infrastructure.Chat.ChatAcceptanceEntity> ChatAcceptances => Set<SipatOnline.Infrastructure.Chat.ChatAcceptanceEntity>();
    public DbSet<SipatOnline.Infrastructure.Chat.ChatReadEntity> ChatReads => Set<SipatOnline.Infrastructure.Chat.ChatReadEntity>();
    public DbSet<SipatOnline.Infrastructure.Chat.ChatBlockedWordEntity> ChatBlockedWords => Set<SipatOnline.Infrastructure.Chat.ChatBlockedWordEntity>();
    public DbSet<SipatOnline.Infrastructure.Comments.VideoCommentEntity> VideoComments => Set<SipatOnline.Infrastructure.Comments.VideoCommentEntity>();
    public DbSet<SipatOnline.Infrastructure.Comments.VideoCommentReportEntity> VideoCommentReports => Set<SipatOnline.Infrastructure.Comments.VideoCommentReportEntity>();
    public DbSet<SipatOnline.Infrastructure.Comments.VideoLikeEntity> VideoLikes => Set<SipatOnline.Infrastructure.Comments.VideoLikeEntity>();
    public DbSet<SipatOnline.Infrastructure.Comments.CommentLikeEntity> CommentLikes => Set<SipatOnline.Infrastructure.Comments.CommentLikeEntity>();
    public DbSet<SipatOnline.Infrastructure.Help.HelpRequestEntity> HelpRequests => Set<SipatOnline.Infrastructure.Help.HelpRequestEntity>();
    public DbSet<SipatOnline.Infrastructure.Help.HelpMessageEntity> HelpMessages => Set<SipatOnline.Infrastructure.Help.HelpMessageEntity>();
    public DbSet<SipatOnline.Infrastructure.Help.HelpArticleEntity> HelpArticles => Set<SipatOnline.Infrastructure.Help.HelpArticleEntity>();
    public DbSet<SipatOnline.Infrastructure.Profile.UserPictureEntity> UserPictures => Set<SipatOnline.Infrastructure.Profile.UserPictureEntity>();
    public DbSet<SipatOnline.Infrastructure.Profile.UserAvatarEntity> UserAvatars => Set<SipatOnline.Infrastructure.Profile.UserAvatarEntity>();
    public DbSet<SipatOnline.Infrastructure.Signup.SignupLinkEntity> SignupLinks => Set<SipatOnline.Infrastructure.Signup.SignupLinkEntity>();
    public DbSet<SipatOnline.Infrastructure.Signup.SignupRequestEntity> SignupRequests => Set<SipatOnline.Infrastructure.Signup.SignupRequestEntity>();
    public DbSet<SipatOnline.Infrastructure.Signup.SignupRosterEntity> SignupRoster => Set<SipatOnline.Infrastructure.Signup.SignupRosterEntity>();
    public DbSet<SipatOnline.Infrastructure.Tenancy.QuoteRequestEntity> QuoteRequests => Set<SipatOnline.Infrastructure.Tenancy.QuoteRequestEntity>();

    public DbSet<SipatOnline.Infrastructure.Tenancy.CompanyLetterEntity> CompanyLetters => Set<SipatOnline.Infrastructure.Tenancy.CompanyLetterEntity>();
    public DbSet<SipatOnline.Infrastructure.Tenancy.MarketCompanyEntity> MarketCompanies => Set<SipatOnline.Infrastructure.Tenancy.MarketCompanyEntity>();
    public DbSet<SipatOnline.Infrastructure.Tenancy.SiteOrderEntity> SiteOrders => Set<SipatOnline.Infrastructure.Tenancy.SiteOrderEntity>();
    public DbSet<SipatOnline.Infrastructure.Tenancy.DirectSaleEntity> DirectSales => Set<SipatOnline.Infrastructure.Tenancy.DirectSaleEntity>();

    public DbSet<SipatOnline.Infrastructure.Tenancy.PaymentAccountEntity> PaymentAccounts => Set<SipatOnline.Infrastructure.Tenancy.PaymentAccountEntity>();
    public DbSet<SipatOnline.Infrastructure.Tenancy.SiteMailEntity> SiteMails => Set<SipatOnline.Infrastructure.Tenancy.SiteMailEntity>();

    public DbSet<SipatOnline.Infrastructure.Learning.Draws.PrizeDrawEntity> PrizeDraws => Set<SipatOnline.Infrastructure.Learning.Draws.PrizeDrawEntity>();
    public DbSet<SipatOnline.Infrastructure.Learning.Draws.PrizeDrawEntryEntity> PrizeDrawEntries => Set<SipatOnline.Infrastructure.Learning.Draws.PrizeDrawEntryEntity>();
    public DbSet<SipatOnline.Infrastructure.Learning.Draws.PrizeDrawPickEntity> PrizeDrawPicks => Set<SipatOnline.Infrastructure.Learning.Draws.PrizeDrawPickEntity>();
    public DbSet<SipatOnline.Infrastructure.Learning.Draws.PrizeDrawPhotoEntity> PrizeDrawPhotos => Set<SipatOnline.Infrastructure.Learning.Draws.PrizeDrawPhotoEntity>();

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
