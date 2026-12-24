using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using SipatOnline.BuildingBlocks.Application;

namespace SipatOnline.Infrastructure.Retention;

/// <summary>The one worker behind every <see cref="IRetention"/> the modules register.</summary>
public static class RetentionServices
{
    public static IServiceCollection AddRetention(this IServiceCollection services)
    {
        services.AddOptions<RetentionOptions>().BindConfiguration(RetentionOptions.SectionName)
            .Validate(options => options.IsValid, $"{RetentionOptions.SectionName}: the times must be greater than zero.")
            .ValidateOnStart();
        services.AddSingleton(provider => provider.GetRequiredService<IOptions<RetentionOptions>>().Value);
        services.AddHostedService<RetentionWorker>();
        return services;
    }
}
