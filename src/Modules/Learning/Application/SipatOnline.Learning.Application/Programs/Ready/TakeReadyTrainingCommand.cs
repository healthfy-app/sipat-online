namespace SipatOnline.Learning.Application.Programs.Ready;

public sealed record TakeReadyTrainingCommand(Guid SipatId, ReadyTraining Ready, DateOnly? EndsOn, bool? OpensByDay);
