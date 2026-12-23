using Microsoft.Extensions.DependencyInjection;

namespace SipatOnline.Infrastructure.Paces;

internal static class WritingPaceServices
{
    public static IServiceCollection AddWritingPace(this IServiceCollection services)
    {
        services.AddOptions<WritingPaceOptions>().BindConfiguration(WritingPaceOptions.SectionName)
            .Validate(options => options.IsValid, $"{WritingPaceOptions.SectionName}: the number of writes and the window must be greater than zero.")
            .ValidateOnStart();
        return services.AddSingleton<WritingPace>();
    }
}
