using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Application.Plans;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Catalog;
using SipatOnline.Learning.Domain.Catalog;
using SipatOnline.Learning.Domain.Games;
using SipatOnline.Learning.Domain.Programs;

namespace SipatOnline.Learning.Application.Certificates;

/// <summary>What the certificates of a participant are worked out from (<see cref="CertificateCandidates"/>).</summary>
/// <param name="Contents">The days and courses given to them, of every training.</param>
/// <param name="Lessons">The videos of the current version of each of those contents.</param>
/// <param name="Trainings">The trainings those contents are of.</param>
/// <param name="Issued">The certificates they already have, of those trainings and of any other.</param>
public sealed record CertificateFacts(
    CertificateHolder Holder,
    IReadOnlyList<CertifiedContent> Contents,
    IReadOnlyList<CertifiedLesson> Lessons,
    IReadOnlyList<CertifiedTraining> Trainings,
    IReadOnlyList<ParticipationCertificate> Issued);
