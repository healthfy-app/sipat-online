using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Engagement.Application.Auditing;

/// <summary>
/// What a change leaves in the history: its line or, when it found everything as it was asked to be, none. Reporting the
/// same message twice, or switching on what is already on, changes nothing.
/// </summary>
public sealed record ChangeTrace(IReadOnlyList<AuditRecord> Lines)
{
    /// <summary>Nothing changed.</summary>
    public static Result<ChangeTrace> None { get; } = Result<ChangeTrace>.Success(new ChangeTrace([]));

    public static Result<ChangeTrace> Of(AuditRecord line) => Result<ChangeTrace>.Success(new ChangeTrace([line]));

    /// <summary>The line, only when something did change.</summary>
    public static Result<ChangeTrace> When(bool changed, AuditRecord line) => changed ? Of(line) : None;
}
