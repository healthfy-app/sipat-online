using Microsoft.Extensions.DependencyInjection;
using SipatOnline.Learning.Application.Reports;

namespace SipatOnline.Learning.Infrastructure.Reports;

/// <summary>How the people of a company are in their trainings.</summary>
internal static class ReportServices
{
    public static IServiceCollection AddParticipationReports(this IServiceCollection services)
    {
        services.AddScoped<IParticipationReads, EfParticipationReads>();
        services.AddScoped<IParticipantOutcomeReads, EfParticipantOutcomeReads>();
        return services;
    }
}
