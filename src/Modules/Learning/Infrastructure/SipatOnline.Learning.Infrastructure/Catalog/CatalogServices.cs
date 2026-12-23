using Microsoft.Extensions.DependencyInjection;
using SipatOnline.Learning.Application.Catalog;

namespace SipatOnline.Learning.Infrastructure.Catalog;

/// <summary>The trainings of the catalog: what they hold, their pictures and what a company sees of them.</summary>
internal static class CatalogServices
{
    public static IServiceCollection AddCourseCatalog(this IServiceCollection services)
    {
        services.AddScoped<ICourseReads, EfCourseReads>();
        services.AddScoped<ICourseStore, EfCourseStore>();
        services.AddScoped<ICourseContentStore, EfCourseContentStore>();
        services.AddScoped<ICourseCoverStore, EfCourseCoverStore>();
        services.AddScoped<ICompanyCatalogReads, EfCompanyCatalogReads>();
        services.AddScoped<ICourseTrainingTitles, EfCourseTrainingTitles>();
        services.AddScoped<ITrainingCheckpointModels, EfTrainingCheckpointModels>();
        services.AddScoped<CatalogAccessGrant>();
        services.AddScoped<CatalogAccess>();
        services.AddScoped<PlatformCourses>();
        services.AddScoped<CourseStructure>();
        services.AddScoped<CourseCovers>();
        return services;
    }
}
