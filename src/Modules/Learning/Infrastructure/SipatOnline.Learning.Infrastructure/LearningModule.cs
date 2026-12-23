using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using SipatOnline.Learning.Application;
using SipatOnline.Learning.Application.Activities;
using SipatOnline.Learning.Application.Catalog;
using SipatOnline.Learning.Application.Covers;
using SipatOnline.Learning.Application.Draws;
using SipatOnline.Learning.Application.Games;
using SipatOnline.Learning.Application.Lessons;
using SipatOnline.Learning.Application.Participation;
using SipatOnline.Learning.Application.Programs;
using SipatOnline.Learning.Application.Quality;
using SipatOnline.Learning.Application.Reach;
using SipatOnline.Learning.Application.Reports;
using SipatOnline.Learning.Application.Tracks;
using SipatOnline.Learning.Infrastructure.Activities;
using SipatOnline.Learning.Infrastructure.Audiences;
using SipatOnline.Learning.Infrastructure.Certificates;
using SipatOnline.Learning.Infrastructure.Covers;
using SipatOnline.Learning.Infrastructure.Draws;
using SipatOnline.Learning.Infrastructure.Programs;
using SipatOnline.Learning.Infrastructure.Quality;
using SipatOnline.Learning.Infrastructure.Reach;
using SipatOnline.Learning.Infrastructure.Reports;

namespace SipatOnline.Learning.Infrastructure;

/// <summary>The use cases of the Learning module and what they share. The host adds it with one call.</summary>
public static class LearningModule
{
    public static IServiceCollection AddLearningModule(this IServiceCollection services)
    {
        services.AddSingleton(provider => provider.GetRequiredService<IOptions<LearningProgressOptions>>().Value);
        services.AddScoped<LearningActor>();
        services.AddScoped<LearningChanges>();
        services.AddScoped<IReachedPeople, ReachedPeople>();
        services.AddScoped<IReachedTrainings, ReachedTrainings>();
        services.AddScoped<AssignedTracks>();
        services.AddScoped<AssignedLessons>();
        services.AddScoped<ProgressSaving>();
        services.AddScoped<ITrainingCovers, EfTrainingCovers>();
        services.AddScoped<IActivityStore, EfActivityStore>();
        services.AddScoped<ParticipantActivities>();
        services.AddScoped<IParticipantOutcomeReads, EfParticipantOutcomeReads>();
        services.AddScoped<LessonAccess>();
        services.AddScoped<CompanyQualityReading>();
        services.AddSingleton<IPlaybackQualityPdfRenderer, PlaybackQualityPdfRenderer>();
        services.AddScoped<IProgramTrainings, EfProgramTrainings>();
        services.AddScoped<IProgramQueries, EfProgramQueries>();
        services.AddScoped<IProgramDays, EfProgramDays>();
        services.AddScoped<IProgramContents, EfProgramContents>();
        services.AddScoped<IProgramPlan, ProgramPlanAdapter>();
        services.AddScoped<IProgramDelivery, ProgramDeliveryAdapter>();
        services.AddScoped<ProgramAccess>();
        services.AddScoped<INewTrainings, NewTrainingsAdapter>();
        services.AddScoped<SipatOnline.Learning.Application.Catalog.ICourseTrainingTitles, Catalog.EfCourseTrainingTitles>();
        services.AddScoped<SipatOnline.Learning.Application.Catalog.ITrainingCheckpointModels, Catalog.EfTrainingCheckpointModels>();
        // who a training being created is for, read for the Sipats module
        services.AddScoped<SipatOnline.Sipats.Application.Sipats.ISipatEventAudiences, SipatEventAudiences>();
        services.AddScoped<ProgramAudit>();
        services.AddScoped<BlockedVideos>();
        services.AddScoped<ProgramRules>();
        services.AddScoped<ProgramReading>();
        services.AddScoped<ProgramSaving>();
        services.AddScoped<ProgramPublishing>();
        services.AddScoped<ProgramLaunching>();
        services.AddScoped<ProgramDeleting>();
        services.AddScoped<ReadyCatalog>();
        services.AddScoped<GameLibraryAccess>();
        services.AddScoped<CatalogAccess>();
        services.AddScoped<PlatformCourses>();
        services.AddScoped<CourseStructure>();
        services.AddScoped<CourseCovers>();
        services.AddScoped<VideoLibrary>();
        services.AddScoped<VideoPreview>();
        services.AddScoped<NewVideos>();
        services.AddScoped<VideoUpload>();
        services.AddScoped<DirectVideoUpload>();
        services.AddScoped<ChunkedVideoUpload>();
        services.AddScoped<ExternalVideoRegistration>();
        services.AddScoped<EfDrawStore>();
        services.AddScoped<IDrawStore>(provider => provider.GetRequiredService<EfDrawStore>());
        services.AddScoped<IScheduledDrawStore>(provider => provider.GetRequiredService<EfDrawStore>());
        services.AddScoped<IDrawDirectory, EfDrawDirectory>();
        services.AddScoped<DrawAccess>();
        services.AddScoped<DrawUrn>();
        services.AddScoped<DrawReading>();
        services.AddScoped<CompanyDrawsReading>();
        services.AddScoped<DrawSchedule>();
        services.AddSingleton<IDrawMemory, DrawMemory>();
        services.AddScoped<DrawLiveReading>();
        services.AddScoped<ScheduledDrawRunner>();
        services.AddHostedService<ScheduledDrawWorker>();
        services.AddCertificates();
        services.AddUseCases(typeof(CreateTrack).Assembly);
        return services;
    }
}
