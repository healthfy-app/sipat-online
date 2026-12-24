namespace SipatOnline.Learning.Application.Certificates;

/// <summary>What is asked of each place of the template of the company of the request.</summary>
public sealed record SaveCertificateTemplateCommand(SentPicture Cover, SentPicture Emblem, SentPicture Footer);
