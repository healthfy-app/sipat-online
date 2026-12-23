using SipatOnline.DevelopmentData;
using SipatOnline.Engagement.Infrastructure;
using SipatOnline.Identity.Infrastructure;
using SipatOnline.Infrastructure;
using SipatOnline.Infrastructure.Pictures;
using SipatOnline.Learning.Infrastructure;
using SipatOnline.Sipats.Infrastructure;
using SipatOnline.Tenancy.Infrastructure;

namespace SipatOnline.Api.Hosting;

/// <summary>The modules of the platform, each with one call, over what they all share.</summary>
internal static class ModuleServices
{
    public static WebApplicationBuilder AddSipatModules(this WebApplicationBuilder builder)
    {
        builder.Services.AddSipatInfrastructure(builder.Configuration);
        builder.Services.AddTenancyModule(builder.Configuration);
        builder.Services.AddLearningVideos(builder.Configuration);
        builder.Services.AddLearningModule();
        builder.Services.AddSipatsModule();
        builder.Services.AddEngagementModule();
        builder.Services.AddIdentityModule();
        builder.Services.AddLightPictures(builder.Configuration);
        // last: its videos take the place of the library's, and its companies come after what each module starts with
        if (builder.Environment.IsDevelopment()) builder.Services.AddDevelopmentData();
        return builder;
    }
}
