using Microsoft.Extensions.DependencyInjection;
using SipatOnline.Infrastructure;
using SipatOnline.Learning.Application;
using SipatOnline.Learning.Application.Tracks;
using SipatOnline.Learning.Infrastructure.Audiences;
using SipatOnline.Learning.Infrastructure.Catalog;
using SipatOnline.Learning.Infrastructure.Certificates;
using SipatOnline.Learning.Infrastructure.Distribution;
using SipatOnline.Learning.Infrastructure.Draws;
using SipatOnline.Learning.Infrastructure.Games;
using SipatOnline.Learning.Infrastructure.Participation;
using SipatOnline.Learning.Infrastructure.Playback;
using SipatOnline.Learning.Infrastructure.Programs;
using SipatOnline.Learning.Infrastructure.Quality;
using SipatOnline.Learning.Infrastructure.Ranking;
using SipatOnline.Learning.Infrastructure.Reach;
using SipatOnline.Learning.Infrastructure.Reports;
using SipatOnline.Learning.Infrastructure.SipatPrograms;
using SipatOnline.Learning.Infrastructure.Tracks;

namespace SipatOnline.Learning.Infrastructure;

/// <summary>The Learning module, one area at a time: each folder says what it needs. The host adds it with one call.</summary>
public static class LearningModule
{
    public static IServiceCollection AddLearningModule(this IServiceCollection services)
    {
        services.AddScoped<LearningActor>();
        services.AddSingleton<IShortMemory, ShortMemory>();
        services.AddCompanyReach();
        services.AddTrainingAudiences();
        services.AddCourseCatalog();
        services.AddGameLibrary();
        services.AddVideoLibrary();
        services.AddTrainingPrograms();
        services.AddReadySipats();
        services.AddDayDistribution();
        services.AddTracks();
        services.AddParticipation();
        services.AddVideoPlayback();
        services.AddPlaybackQuality();
        services.AddParticipationReports();
        services.AddGameRanking();
        services.AddDraws();
        services.AddCertificates();
        services.AddUseCases(typeof(CreateTrack).Assembly);
        return services;
    }
}
