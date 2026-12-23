namespace SipatOnline.Learning.Domain.Games;

public sealed record GameQuestion(string Text, IReadOnlyList<string> Options, int CorrectIndex);
