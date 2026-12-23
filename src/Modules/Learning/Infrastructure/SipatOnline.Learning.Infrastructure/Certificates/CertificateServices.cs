using Microsoft.Extensions.DependencyInjection;
using SipatOnline.Learning.Application.Certificates;
using SipatOnline.Learning.Application.CompanyCertificates;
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
        services.AddScoped<CertificateCandidates>();
        services.AddScoped<CertificateTemplates>();
        services.AddScoped<ICertificateStore, EfCertificateStore>();
        services.AddScoped<ICertificateTemplateStore, EfCertificateTemplateStore>();
        services.AddScoped<ICertificateLogoStore, EfCertificateLogoStore>();
        services.AddScoped<ICompanyCertificateQueries, EfCompanyCertificateQueries>();
        services.AddSingleton<ICertificatePictures, CertificatePictureReader>();
        services.AddSingleton<ICertificatePdfRenderer, CertificatePdfRenderer>();
        services.AddScoped<ICertificateDocuments, CertificateDocuments>();
        services.AddScoped<CertificateAutoIssuer>();

        services.AddOptions<CertificateArchiveOptions>().BindConfiguration(CertificateArchiveOptions.SectionName)
            .Validate(options => options.IsValid, $"{CertificateArchiveOptions.SectionName}: the pause must be positive, shorter than the interval, and the full sweep no more often than it.")
            .ValidateOnStart();
        services.AddSingleton<CertificateArchiveSignal>();
        services.AddScoped<CertificateArchiver>();
        services.AddHostedService<CertificateArchiveWorker>();
        return services;
    }
}
