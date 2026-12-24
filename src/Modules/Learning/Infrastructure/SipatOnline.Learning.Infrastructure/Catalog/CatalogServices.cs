using Microsoft.Extensions.DependencyInjection;
using SipatOnline.Learning.Application.Catalog;
using SipatOnline.Learning.Application.Catalog.Covers;
using SipatOnline.Learning.Application.Catalog.Offered;
using SipatOnline.Learning.Application.Categories;
using SipatOnline.Learning.Application.CompanyTrainings;
using SipatOnline.Learning.Application.PlanSubjects;
using SipatOnline.Learning.Application.Reach;
using SipatOnline.Learning.Application.Subjects;
using SipatOnline.Learning.Infrastructure.Categories;
using SipatOnline.Learning.Infrastructure.CompanyTrainings;
using SipatOnline.Learning.Infrastructure.PlanSubjects;
using SipatOnline.Learning.Infrastructure.Reach;
using SipatOnline.Learning.Infrastructure.Subjects;

namespace SipatOnline.Learning.Infrastructure.Catalog;

/// <summary>The catalog: its trainings, what they hold and how they are found, and what each plan and each company sees of it.</summary>
internal static class CatalogServices
{
    public static IServiceCollection AddCourseCatalog(this IServiceCollection services)
    {
        services.AddScoped<ICourseReads, EfCourseReads>();
        services.AddScoped<ICourseStore, EfCourseStore>();
        services.AddScoped<ITrainingGrids, EfTrainingGrids>();
        services.AddScoped<ITrainingCheckpoints, EfTrainingCheckpoints>();
        services.AddScoped<ModelCheckpoints>();
        services.AddScoped<ICourseCoverStore, EfCourseCoverStore>();
        services.AddScoped<ICategoryStore, EfCategoryStore>();
        services.AddScoped<ISubjectStore, EfSubjectStore>();
        services.AddScoped<IVideoSubjectStore, EfVideoSubjectStore>();
        services.AddScoped<IPlanSubjectStore, EfPlanSubjectStore>();
        services.AddScoped<ICompanyDirectory, EfCompanyDirectory>();
        services.AddScoped<ICompanyCatalogReads, EfCompanyCatalogReads>();
        services.AddScoped<ICourseTrainingTitles, CourseTrainingTitles>();
        services.AddScoped<CatalogAccessGrant>();
        services.AddScoped<CatalogAccess>();
        services.AddScoped<CourseVideoRules>();
        services.AddScoped<CourseChanges>();
        services.AddScoped<CourseDetailsChange>();
        services.AddScoped<CourseCopying>();
        services.AddScoped<CatalogLabelReading>();
        services.AddScoped<ICompanyTrainings, EfCompanyTrainings>();
        services.AddScoped<CompanyTrainingDoor>();
        return services;
    }
}
