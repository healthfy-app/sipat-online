using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Catalog;

namespace SipatOnline.Learning.Application;

public sealed record LearningActivity(string Id, GameModule Module, int AfterVideoCount,
    Guid? LessonId, long? TimeMilliseconds, string? Outcome);
/// <summary>How one question of a game was answered: its place in the game, whether it was right, and the alternative chosen.</summary>
public sealed record GameAnswer(int Index, bool Correct, int? Chosen = null);
/// <param name="OpensOn">The date the day of the games opens on; null when it is open since it was delivered.</param>
/// <param name="EndsAt">When the training of the day ends; null when the day has no training to end.</param>
public sealed record LearningActivities(Guid RevisionId, IReadOnlyList<LearningActivity> Items, DateOnly? OpensOn = null,
    DateTimeOffset? EndsAt = null);
public sealed record CertificateLogo(byte[] Data, string ContentType);
public sealed record ParticipationCertificate(Guid Id, Guid TenantId, Guid ParticipantId, Guid SipatEventId,
    string ParticipantName, string CompanyName, string EventTitle, DateTimeOffset StartsAt,
    DateTimeOffset EndsAt, long DurationMilliseconds, DateTimeOffset IssuedAt, bool IsDemonstration,
    string CompletionBasis, CertificateLogo? CompanyLogo = null, Guid? TemplateId = null,
    [property: System.Text.Json.Serialization.JsonIgnore] CertificateTemplate? Template = null,
    // the contents the participant concluded, in the order of the training (absent on certificates issued before they were listed)
    IReadOnlyList<string>? Courses = null,
    // some of its pictures came after it was issued: the PDF saved in the archive does not have them
    [property: System.Text.Json.Serialization.JsonIgnore] bool PicturesCompleted = false);
/// <summary>The pictures a company puts on its certificates: a cover across the top, an emblem and a picture in the footer.
/// A certificate keeps the pictures it was issued with; a place that was empty then takes the company's picture of now.</summary>
public sealed record CertificateTemplate(CertificateLogo? Cover, CertificateLogo? Emblem, CertificateLogo? Footer);
public sealed record CertificateEligibility(Guid SipatEventId, string EventTitle, int TotalCourses,
    int CompletedCourses, bool IsEligible, ParticipationCertificate? Certificate, bool HasCompanyLogo,
    DateTimeOffset StartsAt = default, DateTimeOffset EndsAt = default);
public sealed record CertificateCandidate(ParticipationCertificate Snapshot, int TotalCourses,
    int CompletedCourses, bool IsEligible);
/// <summary>Someone who watched every video of a training and has no certificate of it yet.</summary>
/// <param name="CompletedAt">When they finished the last of those videos: the date printed on the certificate.</param>
public sealed record PendingCertificate(Guid TenantId, Guid ParticipantId, Guid SipatEventId, DateTimeOffset CompletedAt);

public interface ILearningEngagementStore
{
    Task<LearningActivities?> GetActivitiesAsync(Guid tenantId, Guid participantId, Guid trackId, CancellationToken token);
    /// <summary>Keeps the best points of the game: a later, weaker attempt changes nothing.</summary>
    Task SaveOutcomeAsync(Guid tenantId, Guid participantId, Guid revisionId, string activityId, string outcome,
        Guid gameModuleId, int score, int stars, IReadOnlyList<GameAnswer> answers, CancellationToken token);
    /// <summary>What the participant said of a game they finished: liked it, did not, or took it back (null).</summary>
    Task SaveReactionAsync(Guid tenantId, Guid participantId, Guid revisionId, string activityId, Guid gameModuleId, bool? liked, CancellationToken token);
    Task<IReadOnlyList<CertificateCandidate>> GetCertificateCandidatesAsync(Guid tenantId, Guid participantId, CancellationToken token);
    Task<Result<ParticipationCertificate>> IssueAsync(ParticipationCertificate certificate, CancellationToken token);
    /// <summary>Who concluded a training and has no certificate of it, in every company, at most <paramref name="limit"/>.</summary>
    Task<IReadOnlyList<PendingCertificate>> ListPendingCertificatesAsync(int limit, CancellationToken token);
    /// <param name="others">Besides the person's own, the certificates of these people of the company; null is only their own.</param>
    Task<ParticipationCertificate?> FindCertificateAsync(Guid tenantId, Guid participantId, Guid certificateId, PeopleScope? others, CancellationToken token);
}

public interface ICertificatePdfRenderer
{
    byte[] Render(ParticipationCertificate certificate);
}

/// <summary>
/// The certificate is issued as soon as the person concludes the training, not only when they open "Certificados": the
/// company finds in its list everyone who concluded. The date on it is the day they finished the last video.
/// </summary>
public sealed class CertificateAutoIssuer(ILearningEngagementStore store)
{
    /// <summary>How many it looks at in a round; the rest are issued in the next ones.</summary>
    public const int BatchSize = 200;

    /// <summary>How many certificates it issued.</summary>
    public async Task<int> IssuePendingAsync(CancellationToken token)
    {
        var issued = 0;
        foreach (var pending in await store.ListPendingCertificatesAsync(BatchSize, token))
        {
            token.ThrowIfCancellationRequested();
            // the store fills the certificate from the training and checks again, inside its transaction, that the person
            // concluded it: only the id and the date are taken from here
            var request = new ParticipationCertificate(Guid.NewGuid(), pending.TenantId, pending.ParticipantId,
                pending.SipatEventId, string.Empty, string.Empty, string.Empty, default, default, 0, pending.CompletedAt,
                false, string.Empty);
            if ((await store.IssueAsync(request, token)).IsSuccess) issued++;
        }

        return issued;
    }
}

public sealed class LearningEngagementService(
    ITenantContext tenantContext, ICurrentActor actor, ICompanyReach companyReach, ILearningEngagementStore store,
    IAuditTrail audit, TimeProvider timeProvider)
{
    private bool TryIdentity(out Guid tenantId, out Guid participantId)
    {
        tenantId = tenantContext.CurrentTenantId?.Value ?? Guid.Empty;
        participantId = Guid.Empty;
        return tenantId != Guid.Empty && Guid.TryParse(actor.UserId, out participantId);
    }

    public async Task<Result<IReadOnlyList<CertificateEligibility>>> ListCertificatesAsync(CancellationToken token)
    {
        if (!TryIdentity(out var tenantId, out var participantId) || !actor.IsInRole(PlatformRoles.Participant))
            return Failure<IReadOnlyList<CertificateEligibility>>("learning.forbidden", "Acesso não autorizado.");
        var candidates = await store.GetCertificateCandidatesAsync(tenantId, participantId, token);
        return Result<IReadOnlyList<CertificateEligibility>>.Success(candidates.Select(item =>
            new CertificateEligibility(item.Snapshot.SipatEventId, item.Snapshot.EventTitle, item.TotalCourses,
                item.CompletedCourses, item.IsEligible, item.Snapshot.IssuedAt == default ? null : item.Snapshot,
                item.Snapshot.CompanyLogo is not null, item.Snapshot.StartsAt, item.Snapshot.EndsAt))
            .OrderByDescending(item => item.StartsAt).ToArray());
    }

    public async Task<Result<ParticipationCertificate>> IssueAsync(Guid sipatEventId, CancellationToken token)
    {
        if (!TryIdentity(out var tenantId, out var participantId) || !actor.IsInRole(PlatformRoles.Participant))
            return Failure<ParticipationCertificate>("learning.forbidden", "Acesso não autorizado.");
        var candidates = await store.GetCertificateCandidatesAsync(tenantId, participantId, token);
        var candidate = candidates.SingleOrDefault(item => item.Snapshot.SipatEventId == sipatEventId);
        if (candidate is null)
            return Failure<ParticipationCertificate>("learning.sipat_not_found", "O treinamento não foi encontrado para este participante.");
        if (candidate.Snapshot.IssuedAt != default) return Result<ParticipationCertificate>.Success(candidate.Snapshot);
        if (!candidate.IsEligible)
            return Failure<ParticipationCertificate>("learning.certificate_pending", "Conclua todos os cursos atribuídos a este treinamento para emitir o certificado.");
        var issued = await store.IssueAsync(candidate.Snapshot with { Id = Guid.NewGuid(), IssuedAt = timeProvider.GetUtcNow() }, token);
        if (!issued.IsSuccess) return issued;
        await audit.WriteNowAsync(new AuditRecord(actor.UserId!, new TenantId(tenantId),
            "learning.certificate.requested", "participation_certificate", issued.Value.Id.ToString("D"), timeProvider.GetUtcNow()), token);
        return issued;
    }

    public async Task<Result<ParticipationCertificate>> FindCertificateAsync(Guid id, CancellationToken token)
    {
        if (!TryIdentity(out var tenantId, out var participantId))
            return Failure<ParticipationCertificate>("learning.forbidden", "Acesso não autorizado.");
        // the operation reads a company's certificates from its own pages, with the company in the address
        var reach = await companyReach.CurrentAsync(token);
        var others = reach.Level != CompanyLevel.Operation && reach.Manages ? reach.Narrow(PeopleScope.Everyone) : null;
        var certificate = await store.FindCertificateAsync(tenantId, participantId, id, others, token);
        return certificate is null
            ? Failure<ParticipationCertificate>("learning.certificate_not_found", "Certificado não encontrado.")
            : Result<ParticipationCertificate>.Success(certificate);
    }

    private static Result<T> Failure<T>(string code, string message) where T : notnull =>
        Result<T>.Failure(new DomainError(code, message));
}
