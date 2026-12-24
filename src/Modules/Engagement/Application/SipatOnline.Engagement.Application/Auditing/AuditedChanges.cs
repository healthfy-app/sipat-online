using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Engagement.Application.Auditing;

/// <summary>The two ways the chat, the comments and the help write through <see cref="AuditedChange"/>.</summary>
public static class AuditedChanges
{
    /// <summary>A change that says itself what it leaves in the history. What it refuses is not kept.</summary>
    public static async Task<Result<Done>> KeepAsync(
        this AuditedChange changes, Func<CancellationToken, Task<Result<ChangeTrace>>> change, CancellationToken cancellationToken) =>
        (await changes.RunAsync(change, trace => trace.Lines, cancellationToken)).AsDone();

    /// <summary>Only the line, with nothing changed: an attempt that was refused, or a visit.</summary>
    public static Task NoteAsync(this AuditedChange changes, AuditRecord line, CancellationToken cancellationToken) =>
        changes.RunAsync(_ => Task.FromResult(Done.Success), _ => line, cancellationToken);
}
