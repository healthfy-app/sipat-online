namespace SipatOnline.Learning.Contracts;

/// <summary>How many lessons a person was given, and how many of them they finished.</summary>
public sealed record LessonTally(int Given, int Finished)
{
    public static LessonTally None { get; } = new(0, 0);
}
