namespace SipatOnline.Learning.Application.CompanyCertificates;

/// <param name="Skip">How many people were already shown.</param>
public sealed record CertificatePeopleQuery(CertificateFilter Filter, int Skip);
