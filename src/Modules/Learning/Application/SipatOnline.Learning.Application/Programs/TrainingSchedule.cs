namespace SipatOnline.Learning.Application.Programs;

/// <summary>When a training can be taken: until which date, when it has one of its own, and whether its days open each on its date.</summary>
public sealed record TrainingSchedule(DateOnly? EndsOn, bool OpensByDay);
