namespace SipatOnline.Learning.Domain.Programs;

/// <summary>A SIPAT program built once by the operator and applied to any company's SIPAT.</summary>
public sealed record SipatProgram(Guid Id, string Title, IReadOnlyList<ProgramDay> Days, DateTimeOffset CreatedAt);
