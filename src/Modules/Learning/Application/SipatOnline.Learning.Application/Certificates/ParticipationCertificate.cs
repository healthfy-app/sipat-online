using System.Text.Json.Serialization;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Application.Plans;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Catalog;
using SipatOnline.Learning.Domain.Catalog;
using SipatOnline.Learning.Domain.Games;
using SipatOnline.Learning.Domain.Programs;

namespace SipatOnline.Learning.Application.Certificates;

/// <summary>
/// A certificate as it was issued: what it says never changes, whatever happens to the person or to the training. It is kept
/// as JSON, so the names of its fields are part of what is stored.
/// </summary>
/// <param name="Template">The pictures it is drawn with, put on it only to be drawn (<see cref="DrawnPictures"/>).</param>
/// <param name="Courses">
/// The contents the participant concluded, in the order of the training (absent on certificates issued before they were listed).
/// </param>
public sealed record ParticipationCertificate(Guid Id, Guid TenantId, Guid ParticipantId, Guid SipatEventId,
    string ParticipantName, string CompanyName, string EventTitle, DateTimeOffset StartsAt,
    DateTimeOffset EndsAt, long DurationMilliseconds, DateTimeOffset IssuedAt, bool IsDemonstration,
    string CompletionBasis, CertificateLogo? CompanyLogo = null, Guid? TemplateId = null,
    [property: JsonIgnore] CertificateTemplate? Template = null,
    IReadOnlyList<string>? Courses = null);
