namespace SipatOnline.Learning.Endpoints.Certificates;

public sealed record CertificateTemplateRequest(
    string? CoverBase64 = null, bool RemoveCover = false,
    string? EmblemBase64 = null, bool RemoveEmblem = false,
    string? FooterBase64 = null, bool RemoveFooter = false);
