namespace SipatOnline.Learning.Application.Certificates.Pictures;

/// <summary>A picture sent for a certificate: its type when the PDF can draw it, or why it was refused.</summary>
public sealed record PictureCheck(string? ContentType, string? Refusal);
