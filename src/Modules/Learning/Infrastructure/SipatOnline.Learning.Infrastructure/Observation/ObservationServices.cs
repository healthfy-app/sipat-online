using Microsoft.Extensions.DependencyInjection;
using SipatOnline.Learning.Application.Observation;

namespace SipatOnline.Learning.Infrastructure.Observation;

/// <summary>The participants' side as the operation looks at it. Nothing here writes.</summary>
internal static class ObservationServices
{
    public static IServiceCollection AddObservation(this IServiceCollection services)
    {
        services.AddScoped<IObservedDays, EfObservedDays>();
        services.AddScoped<ObservedCompany>();
        return services;
    }
}
