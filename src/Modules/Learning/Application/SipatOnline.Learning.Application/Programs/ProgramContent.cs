namespace SipatOnline.Learning.Application.Programs;

/// <summary>The content of a training: until when it can be taken and whether its days open each on its date.</summary>
public sealed record ProgramContent(Guid CourseId, DateOnly? EndsOn, bool OpensByDay);
