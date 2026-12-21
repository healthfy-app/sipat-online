using Microsoft.Extensions.DependencyInjection;
using SipatOnline.Learning.Application.Distribution;

namespace SipatOnline.Infrastructure.Learning;

/// <summary>
/// The pieces that deliver a company's trainings to its people, one per job: the decisions live in the Application
/// (<see cref="CourseDistribution"/>, <see cref="ProgramApplying"/>, <see cref="DayDelivery"/>, <see cref="TrackCreation"/>),
/// and here only what reads and writes the rows.
/// </summary>
public static class DistributionServiceCollectionExtensions
{
    public static IServiceCollection AddLearningDistribution(this IServiceCollection services)
    {
        services.AddScoped<CompanyLearningAccess>();
        services.AddScoped<CourseSnapshots>();
        services.AddScoped<DistributionAudit>();
        services.AddScoped<TrackCreation>();
        services.AddScoped<CourseDistribution>();
        services.AddScoped<ProgramApplying>();
        services.AddScoped<DayPreparation>();
        services.AddScoped<DayDelivery>();

        services.AddScoped<ICompanyLearningReads, EfCompanyLearningReads>();
        services.AddScoped<DistributionPeople>();
        services.AddScoped<IDistributionPeople>(provider => provider.GetRequiredService<DistributionPeople>());
        services.AddScoped<IDistributedTracks, EfDistributedTracks>();
        services.AddScoped<ITrackExtras, EfTrackExtras>();
        services.AddScoped<IDayContentReads, EfDayContentReads>();
        services.AddScoped<IDayTracks, EfDayTracks>();
        services.AddScoped<MissingDays>();
        services.AddScoped<SipatOnline.Learning.Application.Participation.ILateDays>(provider => provider.GetRequiredService<MissingDays>());
        services.AddScoped<IMissingDays>(provider => provider.GetRequiredService<MissingDays>());
        services.AddScoped<IAssignedDays, EfAssignedDays>();
        services.AddScoped<AssignmentDelivery>();
        services.AddScoped<IDayAssignments>(provider => provider.GetRequiredService<AssignmentDelivery>());
        services.AddScoped<DayTrackRefresh>();
        services.AddScoped<BonusLessonMerge>();
        services.AddScoped<DayMerge>();
        return services;
    }
}
