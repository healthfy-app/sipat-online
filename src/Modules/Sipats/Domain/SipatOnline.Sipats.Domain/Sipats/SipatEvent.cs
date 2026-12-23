using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Sipats.Domain.Sipats;

/// <summary>
/// A training of a company: its name, what it is about, when it runs and where it stands (draft, out, cancelled). What it
/// shows, day by day, is its content, which is Learning's.
/// </summary>
public sealed class SipatEvent
{
    public const int MaximumDescriptionLength = 2000;

    private SipatEvent(
        Guid id,
        TenantId tenantId,
        SipatEventTitle title,
        string? description,
        DateTimeOffset startsAt,
        DateTimeOffset endsAt,
        DateTimeOffset createdAt)
    {
        Id = id;
        TenantId = tenantId;
        Title = title;
        Description = description;
        StartsAt = startsAt.ToUniversalTime();
        EndsAt = endsAt.ToUniversalTime();
        CreatedAt = createdAt.ToUniversalTime();
        Status = SipatEventStatus.Draft;
    }

    public Guid Id { get; }

    public TenantId TenantId { get; }

    public SipatEventTitle Title { get; private set; }

    public string? Description { get; private set; }

    public DateTimeOffset StartsAt { get; private set; }

    public DateTimeOffset EndsAt { get; private set; }

    public DateTimeOffset CreatedAt { get; }

    public SipatEventStatus Status { get; private set; }

    public static Result<SipatEvent> Create(
        TenantId tenantId,
        string? title,
        string? description,
        DateTimeOffset startsAt,
        DateTimeOffset endsAt,
        DateTimeOffset createdAt)
    {
        if (tenantId.IsEmpty) return Result<SipatEvent>.Failure(SipatEventErrors.CompanyRequired);

        var content = Check(title, description, startsAt, endsAt);
        if (!content.IsSuccess) return Result<SipatEvent>.Failure(content.Error);
        if (createdAt == default) return Result<SipatEvent>.Failure(SipatEventErrors.CreatedAtRequired);

        return Result<SipatEvent>.Success(
            new SipatEvent(Guid.NewGuid(), tenantId, content.Value.Title, content.Value.Description, startsAt, endsAt, createdAt));
    }

    public static Result<SipatEvent> Reconstitute(
        Guid id,
        TenantId tenantId,
        string? title,
        string? description,
        DateTimeOffset startsAt,
        DateTimeOffset endsAt,
        DateTimeOffset createdAt,
        SipatEventStatus status)
    {
        if (id == Guid.Empty) return Result<SipatEvent>.Failure(SipatEventErrors.IdRequired);
        if (tenantId.IsEmpty) return Result<SipatEvent>.Failure(SipatEventErrors.CompanyRequired);

        var content = Check(title, description, startsAt, endsAt);
        if (!content.IsSuccess) return Result<SipatEvent>.Failure(content.Error);
        if (createdAt == default) return Result<SipatEvent>.Failure(SipatEventErrors.CreatedAtRequired);
        if (!Enum.IsDefined(status)) return Result<SipatEvent>.Failure(SipatEventErrors.StatusInvalid);

        return Result<SipatEvent>.Success(
            new SipatEvent(id, tenantId, content.Value.Title, content.Value.Description, startsAt, endsAt, createdAt) { Status = status });
    }

    public Result<SipatEvent> Update(
        string? title,
        string? description,
        DateTimeOffset startsAt,
        DateTimeOffset endsAt)
    {
        var content = Check(title, description, startsAt, endsAt);
        if (!content.IsSuccess) return Result<SipatEvent>.Failure(content.Error);

        Title = content.Value.Title;
        Description = content.Value.Description;
        StartsAt = startsAt.ToUniversalTime();
        EndsAt = endsAt.ToUniversalTime();
        return Result<SipatEvent>.Success(this);
    }

    public Result<SipatEvent> Publish()
    {
        if (Status != SipatEventStatus.Draft) return Result<SipatEvent>.Failure(SipatEventErrors.PublishInvalidState);

        Status = SipatEventStatus.Published;
        return Result<SipatEvent>.Success(this);
    }

    /// <summary>
    /// The training out, for who only needs it so: one already out stays as it is. Two people putting it out at the same
    /// moment both have what they asked for.
    /// </summary>
    public Result<SipatEvent> EnsurePublished() =>
        Status == SipatEventStatus.Published ? Result<SipatEvent>.Success(this) : Publish();

    public Result<SipatEvent> Cancel()
    {
        if (Status == SipatEventStatus.Cancelled) return Result<SipatEvent>.Failure(SipatEventErrors.AlreadyCancelled);

        Status = SipatEventStatus.Cancelled;
        return Result<SipatEvent>.Success(this);
    }

    /// <summary>A cancelled SIPAT comes back as a draft: its days are kept, and it must be published again to reach the participants.</summary>
    public Result<SipatEvent> Reactivate()
    {
        if (Status != SipatEventStatus.Cancelled) return Result<SipatEvent>.Failure(SipatEventErrors.ReactivateInvalidState);

        Status = SipatEventStatus.Draft;
        return Result<SipatEvent>.Success(this);
    }

    /// <summary>The title, the description and the dates, checked in this order: the first that fails is the answer.</summary>
    private static Result<(SipatEventTitle Title, string? Description)> Check(
        string? title,
        string? description,
        DateTimeOffset startsAt,
        DateTimeOffset endsAt)
    {
        var titleResult = SipatEventTitle.Create(title);
        if (!titleResult.IsSuccess) return Result<(SipatEventTitle Title, string? Description)>.Failure(titleResult.Error);

        var normalizedDescription = NormalizeDescription(description);
        if (normalizedDescription is null && !string.IsNullOrWhiteSpace(description))
            return Result<(SipatEventTitle Title, string? Description)>.Failure(SipatEventErrors.DescriptionTooLong);
        if (startsAt == default || endsAt == default) return Result<(SipatEventTitle Title, string? Description)>.Failure(SipatEventErrors.ScheduleRequired);
        if (endsAt <= startsAt) return Result<(SipatEventTitle Title, string? Description)>.Failure(SipatEventErrors.ScheduleInvalid);

        return Result<(SipatEventTitle Title, string? Description)>.Success((titleResult.Value, normalizedDescription));
    }

    private static string? NormalizeDescription(string? description)
    {
        var normalizedDescription = description?.Trim();
        if (string.IsNullOrWhiteSpace(normalizedDescription))
        {
            return null;
        }

        return normalizedDescription.Length <= MaximumDescriptionLength
            ? normalizedDescription
            : null;
    }
}
