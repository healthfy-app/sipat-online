using Microsoft.Extensions.DependencyInjection;
using SipatOnline.Learning.Application.SipatPrograms;

namespace SipatOnline.Learning.Infrastructure.SipatPrograms;

/// <summary>The ready SIPATs the operation leaves for the companies to start from.</summary>
internal static class SipatProgramServices
{
    public static IServiceCollection AddReadySipats(this IServiceCollection services)
    {
        services.AddScoped<ISipatProgramStore, EfSipatProgramStore>();
        services.AddScoped<SipatProgramRules>();
        return services;
    }
}
