using SipatOnline.Learning.Domain.Programs;

namespace SipatOnline.Learning.Application.SipatPrograms;

/// <summary>A program ready to keep: its name trimmed and its days checked.</summary>
public sealed record CleanSipatProgram(string Title, IReadOnlyList<ProgramDay> Days);
