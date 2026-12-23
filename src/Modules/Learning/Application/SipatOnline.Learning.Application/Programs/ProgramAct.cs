using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Learning.Application.Programs;

/// <summary>What the audit says of a change: the company it is of (none, the operation's), the act and what it was done to.</summary>
public sealed record ProgramAct(TenantId? Company, string Action, string SubjectType, Guid SubjectId)
{
    public static ProgramAct OnTraining(string action, ProgramTraining training) =>
        new(new TenantId(training.TenantId), action, "sipat_event", training.Id);
}
