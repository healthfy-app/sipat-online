namespace SipatOnline.Learning.Application.GameMetrics;

/// <summary>How many chose one alternative of a question.</summary>
public sealed record QuestionOptionMetric(string Text, int Count, bool Correct);
