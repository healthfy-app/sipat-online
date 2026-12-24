using Microsoft.Extensions.DependencyInjection;
using SipatOnline.Learning.Application.Programs;
using SipatOnline.Learning.Application.Programs.Launching;
using SipatOnline.Learning.Application.Programs.Ready;
using SipatOnline.Learning.Contracts;

namespace SipatOnline.Learning.Infrastructure.Programs;

/// <summary>The trainings of a company with their days: built, launched, published and deleted.</summary>
internal static class ProgramServices
{
    public static IServiceCollection AddTrainingPrograms(this IServiceCollection services)
    {
        services.AddScoped<IProgramTrainings, EfProgramTrainings>();
        services.AddScoped<IProgramQueries, EfProgramQueries>();
        services.AddScoped<DayBoard>();
        services.AddScoped<IProgramContents, EfProgramContents>();
        services.AddScoped<IProgramPlan, ProgramPlan>();
        services.AddScoped<INewTrainings, NewTrainingsAdapter>();
        // the content a training is born with, made for the Sipats module
        services.AddScoped<ITrainingContents, TrainingContents>();
        services.AddScoped<ProgramAccess>();
        services.AddScoped<ProgramChange>();
        services.AddScoped<BlockedVideos>();
        services.AddScoped<ProgramDayRules>();
        services.AddScoped<ProgramRules>();
        services.AddScoped<ProgramReading>();
        services.AddScoped<ProgramSaving>();
        services.AddScoped<ProgramRelease>();
        services.AddScoped<ProgramLaunching>();
        services.AddScoped<ProgramDeleting>();
        services.AddScoped<ReadyCatalog>();
        return services;
    }
}
