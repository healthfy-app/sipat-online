namespace SipatOnline.Learning.Application.CompanyCertificates;

/// <summary>A page of the people with certificates.</summary>
/// <param name="Total">People found.</param>
/// <param name="Certificates">Their certificates.</param>
/// <param name="Trainings">What the page can be filtered by: on the first page only.</param>
public sealed record CertificatePeople(IReadOnlyList<CertificatePerson> People, int Total, int Certificates, bool More,
    IReadOnlyList<CertificateTraining>? Trainings);
