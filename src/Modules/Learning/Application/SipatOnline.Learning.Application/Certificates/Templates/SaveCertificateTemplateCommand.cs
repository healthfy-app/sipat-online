using SipatOnline.Learning.Application.Certificates.Pictures;

namespace SipatOnline.Learning.Application.Certificates.Templates;

/// <summary>What is asked of each place of the template of the company of the request.</summary>
public sealed record SaveCertificateTemplateCommand(SentPicture Cover, SentPicture Emblem, SentPicture Footer);
