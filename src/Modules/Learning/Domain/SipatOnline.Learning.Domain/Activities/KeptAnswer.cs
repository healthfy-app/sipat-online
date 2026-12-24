namespace SipatOnline.Learning.Domain.Activities;

/// <summary>An answer as it is kept: by the number of its question, which follows it wherever it goes in the game.</summary>
public sealed record KeptAnswer(int Question, bool Correct, int? Chosen = null);
