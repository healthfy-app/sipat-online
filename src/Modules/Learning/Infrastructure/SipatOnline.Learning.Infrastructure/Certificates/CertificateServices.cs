using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Application.Plans;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Infrastructure;
using SipatOnline.Infrastructure.Learning;
using SipatOnline.Infrastructure.Tenancy;
using SipatOnline.Learning.Application.Catalog;
using SipatOnline.Learning.Application.Certificates;
using SipatOnline.Learning.Application.Certificates.Archive;
using SipatOnline.Learning.Application.CompanyCertificates;
using SipatOnline.Learning.Domain.Catalog;
using SipatOnline.Learning.Domain.Games;
using SipatOnline.Learning.Domain.Programs;
using SipatOnline.Learning.Infrastructure.Certificates.Archive;
using SipatOnline.Learning.Infrastructure.CompanyCertificates;

namespace SipatOnline.Learning.Infrastructure.Certificates;

/// <summary>
/// The certificates: who may have one, their pictures, and their PDFs, kept in R2 (or the local folder) in the tree
/// company / unit / sector / person / date.
/// </summary>
internal static class CertificateServices
{
    public static IServiceCollection AddCertificates(this IServiceCollection services)
    {
        services.AddSingleton(provider => new CertificateSettings(provider.GetRequiredService<IHostEnvironment>().IsDevelopment()));
        services.AddScoped<ICertificateFacts, EfCertificateFacts>();
        services.AddScoped<ICertificateStore, EfCertificateStore>();
        services.AddScoped<ICertificateTemplateStore, EfCertificateTemplateStore>();
        services.AddScoped<ICertificateLogoStore, EfCertificateLogoStore>();
        services.AddScoped<ICompanyCertificateQueries, EfCompanyCertificateQueries>();
        services.AddSingleton<ICertificatePictures, CertificatePictureReader>();
        services.AddSingleton<ICertificatePdfRenderer, CertificatePdfRenderer>();
        services.AddSingleton<IZipWriter, ZipWriter>();
        services.AddScoped<CertificateCandidates>();
        services.AddScoped<CertificateIssuing>();
        services.AddScoped<CertificateAutoIssuer>();
        services.AddScoped<CertificateDecoration>();
        services.AddScoped<CertificateOpening>();
        services.AddScoped<CertificateBundle>();
        return services.AddCertificateArchive();
    }

    private static IServiceCollection AddCertificateArchive(this IServiceCollection services)
    {
        services.AddOptions<CertificateArchiveOptions>().BindConfiguration(CertificateArchiveOptions.SectionName)
            .Validate(options => options.IsValid, $"{CertificateArchiveOptions.SectionName}: the pause must be positive, shorter than the interval, and the full sweep no more often than it.")
            .ValidateOnStart();
        services.AddSingleton<CertificateArchiveSignal>();
        services.AddSingleton<ICertificateArchiveLog, CertificateArchiveLog>();
        services.AddSingleton(provider => new CertificateSweep(
            provider.GetRequiredService<TimeProvider>(), provider.GetRequiredService<IOptions<CertificateArchiveOptions>>().Value.FullSweep));
        services.AddScoped<ICertificatePlaces, EfCertificatePlaces>();
        services.AddScoped<CertificateArchiver>();
        services.AddScoped<CertificateRound>();
        services.AddHostedService<CertificateArchiveWorker>();
        return services;
    }
}
