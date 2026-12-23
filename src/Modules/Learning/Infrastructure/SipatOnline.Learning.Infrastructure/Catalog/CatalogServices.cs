using Microsoft.Extensions.DependencyInjection;
using SipatOnline.Learning.Application.Catalog;
using SipatOnline.Learning.Application.Categories;
using SipatOnline.Learning.Application.Games;
using SipatOnline.Learning.Application.Reach;
using SipatOnline.Learning.Application.Subjects;
using SipatOnline.Learning.Infrastructure.Categories;
using SipatOnline.Learning.Infrastructure.Games;
using SipatOnline.Learning.Infrastructure.Reach;
using SipatOnline.Learning.Infrastructure.Subjects;

namespace SipatOnline.Learning.Infrastructure.Catalog;

/// <summary>The catalog: its trainings, what they hold and how they are found, its games, and what a company sees of it.</summary>
internal static class CatalogServices
{
    public static IServiceCollection AddCourseCatalog(this IServiceCollection services)
    {
        services.AddScoped<ICourseReads, EfCourseReads>();
        services.AddScoped<ICourseStore, EfCourseStore>();
        services.AddScoped<ICourseContentStore, EfCourseContentStore>();
        services.AddScoped<ICourseCoverStore, EfCourseCoverStore>();
        services.AddScoped<ICategoryStore, EfCategoryStore>();
        services.AddScoped<ISubjectStore, EfSubjectStore>();
        services.AddScoped<IVideoSubjectStore, EfVideoSubjectStore>();
        services.AddScoped<IGameSubjectStore, EfGameSubjectStore>();
        services.AddScoped<IGameImages, EfGameImages>();
        services.AddScoped<ICompanyDirectory, EfCompanyDirectory>();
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
