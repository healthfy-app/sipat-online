using SipatOnline.Learning.Domain.Programs;

namespace SipatOnline.Learning.Application.Programs.Launching;

/// <summary>What goes out when a training is published: the training as it is while held, and its days.</summary>
public sealed record ProgramLaunch(ProgramTraining Training, IReadOnlyList<ProgramDay> Days);
