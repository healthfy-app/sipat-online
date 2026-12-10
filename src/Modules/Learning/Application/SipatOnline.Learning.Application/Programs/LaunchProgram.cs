using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Catalog;

namespace SipatOnline.Learning.Application.Programs;

/// <summary>Publishes the training and delivers its days. Other published trainings of the company stay as they are.</summary>
public sealed class LaunchProgram(ProgramLaunching launching) : IUseCase<LaunchProgramCommand, ProgramApplication>
{
    public Task<Result<ProgramApplication>> HandleAsync(LaunchProgramCommand command, CancellationToken cancellationToken) =>
        launching.LaunchAsync(command.SipatId, cancellationToken);
}
