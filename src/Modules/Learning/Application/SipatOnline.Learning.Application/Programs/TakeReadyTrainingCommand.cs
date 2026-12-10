namespace SipatOnline.Learning.Application.Programs;

public sealed record TakeReadyTrainingCommand(Guid SipatId, ReadyTraining Ready, DateOnly? EndsOn, bool? OpensByDay);
