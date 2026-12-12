namespace SipatOnline.Learning.Application.Certificates;

public sealed record SaveCertificateTemplateCommand(Guid CompanyId, string ActorId, SentPicture Cover, SentPicture Emblem, SentPicture Footer);
