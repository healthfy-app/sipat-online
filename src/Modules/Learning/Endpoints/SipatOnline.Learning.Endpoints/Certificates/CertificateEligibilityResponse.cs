using SipatOnline.Learning.Application.Certificates;

namespace SipatOnline.Learning.Endpoints.Certificates;

public sealed record CertificateEligibilityResponse(Guid SipatEventId, string EventTitle, int TotalCourses, int CompletedCourses,
    bool IsEligible, bool HasCompanyLogo, CertificateResponse? Certificate)
{
    public static CertificateEligibilityResponse From(CertificateEligibility training) => new(training.SipatEventId, training.EventTitle,
        training.TotalCourses, training.CompletedCourses, training.IsEligible, training.HasCompanyLogo,
        training.Certificate is { } certificate ? CertificateResponse.From(certificate) : null);
}
