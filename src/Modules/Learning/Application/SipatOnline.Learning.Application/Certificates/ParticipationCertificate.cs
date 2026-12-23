using System.Text.Json.Serialization;

namespace SipatOnline.Learning.Application.Certificates;

/// <summary>
/// A certificate as it was issued: what it says never changes, whatever happens to the person or to the training. It is kept
/// as JSON, so the names of its fields are part of what is stored.
/// </summary>
/// <param name="Courses">
/// The contents the participant concluded, in the order of the training (absent on certificates issued before they were listed).
/// </param>
/// <param name="PicturesCompleted">Some of its pictures came after it was issued: the PDF saved in the archive does not have them.</param>
public sealed record ParticipationCertificate(Guid Id, Guid TenantId, Guid ParticipantId, Guid SipatEventId,
    string ParticipantName, string CompanyName, string EventTitle, DateTimeOffset StartsAt,
    DateTimeOffset EndsAt, long DurationMilliseconds, DateTimeOffset IssuedAt, bool IsDemonstration,
    string CompletionBasis, CertificateLogo? CompanyLogo = null, Guid? TemplateId = null,
    [property: JsonIgnore] CertificateTemplate? Template = null,
    IReadOnlyList<string>? Courses = null,
    [property: JsonIgnore] bool PicturesCompleted = false);
