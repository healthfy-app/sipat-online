using SipatOnline.Learning.Domain.Programs;

namespace SipatOnline.Learning.Application.SipatPrograms;

/// <summary>A program as it is written: its name and its days.</summary>
public sealed record SipatProgramDraft(string? Title, IReadOnlyList<ProgramDay>? Days);
