using SipatOnline.Application.UnitTests.Learning.Fakes;
using SipatOnline.Application.UnitTests.Learning.Participation;
using SipatOnline.Application.UnitTests.Tenancy.Fakes;
using SipatOnline.Application.UnitTests.Users;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Application.Plans;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application;
using SipatOnline.Learning.Application.Catalog;
using SipatOnline.Learning.Application.Certificates;
using SipatOnline.Learning.Application.Certificates.Archive;
using SipatOnline.Learning.Domain.Catalog;
using SipatOnline.Learning.Domain.Games;
using SipatOnline.Learning.Domain.Programs;

namespace SipatOnline.Application.UnitTests.Learning.Certificates;

/// <summary>
/// A participant of a company on Ouro with a logo, the trainings given to them (five days each, a video of a minute a day)
/// and their certificates.
/// </summary>
internal sealed class CertificateScene : ICertificateFacts
{
    public const int DaysOfATraining = 5;
    public static readonly DateTimeOffset Now = new(2027, 3, 10, 15, 0, 0, TimeSpan.Zero);

    private readonly ParticipationScene participation = new();
    private readonly List<CertifiedContent> contents = [];
    private readonly List<CertifiedLesson> lessons = [];
    private readonly List<CertifiedTraining> trainings = [];

    public CertificateScene() => Store = new FakeCertificateStore(Journal);

    public LearningParticipant Participant => participation.Participant;

    public List<string> Journal { get; } = [];

    public CompanyPlan Plan { get; init; } = CompanyPlan.Ouro;

    /// <summary>The certificates they already have.</summary>
    public List<ParticipationCertificate> Certificates { get; } = [];

    public FakeCertificateStore Store { get; }

    public FakeCertificateTemplates Templates { get; } = new();

    public FakeCertificateArchive Archive { get; } = new();

    public CertificateArchiveSignal Signal { get; } = new();

    public CertificateCandidates Candidates => new(this, participation.Days, new CertificateSettings(IsDemonstration: false));

    public CertificateIssuing Issuing => new(Candidates, Store, Signal);

    public CertificateDecoration Decoration => new(Templates, new FakeCompanyPlans(Plan));

    public CertificateOpening Opening => new(Decoration, Archive, Archive, Archive);

    public LearningActor Actor(FakeCurrentActor? actor = null) => new(new FakeTenantContext(Participant.Tenant.Value),
        actor ?? new FakeCurrentActor(PlatformRoles.Participant, Participant.Id.ToString()));

    /// <summary>Gives them a training, with so many of its days watched to the end.</summary>
    public Guid Give(int watched, DateTimeOffset? startsAt = null, bool published = true, string reference = "catalog:x")
    {
        var training = new CertifiedTraining(Guid.NewGuid(), "SIPAT", startsAt ?? Now, (startsAt ?? Now).AddDays(DaysOfATraining), published);
        trainings.Add(training);
        for (var day = 1; day <= DaysOfATraining; day++)
        {
            var progress = participation.Watched(day <= watched ? 100_000 : 10_000);
            var given = participation.Give(lessons: [ParticipationScene.Lesson(progress: progress), ParticipationScene.Lesson(isBonus: true)]);
            contents.Add(new CertifiedContent(given.TrackId, training.Id, given.RevisionId, $"Dia {day}", day, null, 1));
            lessons.Add(new CertifiedLesson(given.RevisionId, 60_000, reference, IsBonus: false));
            lessons.Add(new CertifiedLesson(given.RevisionId, 60_000, reference, IsBonus: true));
        }

        return training.Id;
    }

    /// <summary>A certificate they already have, of this training.</summary>
    public ParticipationCertificate Issue(Guid training, DateTimeOffset? issuedAt = null, Guid? template = null)
    {
        var certificate = new ParticipationCertificate(Guid.NewGuid(), Participant.Tenant.Value, Participant.Id, training, "Ana", "Cedro", "SIPAT",
            Now.AddYears(-1), Now.AddYears(-1).AddDays(5), 300_000, issuedAt ?? Now.AddDays(-3), false, string.Empty, TemplateId: template);
        Certificates.Add(certificate);
        return certificate;
    }

    public Task<CertificateFacts> OfAsync(Guid tenantId, Guid participantId, CancellationToken token) => Task.FromResult(new CertificateFacts(
        new CertificateHolder(tenantId, participantId, "Ana", "Cedro", Plan, new CertificateLogo([1], "image/png"), Templates.Current?.Id),
        contents, lessons, trainings, Certificates));
}
