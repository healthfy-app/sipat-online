namespace SipatOnline.Learning.Application.Programs;

/// <summary>What delivering the days of a training did.</summary>
/// <param name="Over">The training is over: the days somebody started stayed as they were.</param>
public sealed record ProgramApplication(int Days, int Created, int Updated, int Kept, bool Over = false);
