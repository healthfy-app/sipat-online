namespace SipatOnline.Learning.Application.Activities;

/// <summary>How one question of a game was answered: its place in the game, whether it was right, and the alternative chosen.</summary>
public sealed record GameAnswer(int Index, bool Correct, int? Chosen = null);
