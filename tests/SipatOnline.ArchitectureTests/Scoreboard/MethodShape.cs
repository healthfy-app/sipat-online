namespace SipatOnline.ArchitectureTests.Scoreboard;

/// <summary>One method of a file: how many lines it has, what it asks for, the decisions it takes and how deep they go.</summary>
internal sealed record MethodShape(string Name, int Lines, int Parameters, int Decisions, int Depth);
