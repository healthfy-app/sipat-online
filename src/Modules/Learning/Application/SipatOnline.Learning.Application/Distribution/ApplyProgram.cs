using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Catalog;
using SipatOnline.Learning.Application.SipatPrograms;

namespace SipatOnline.Learning.Application.Distribution;

/// <summary>
/// Applies a whole program to a company's SIPAT: each day becomes one track made of the videos picked for
/// it, with the day's games delivered after the last video. Applying again is safe: every day takes the program's
/// current content, and in a day with progress nothing anyone did is lost.
/// </summary>
public sealed class ApplyProgram(CompanyLearningAccess companies, ISipatProgramStore programs, DayDelivery days)
    : IUseCase<ApplyProgramCommand, ProgramApplication>
{
    public async Task<Result<ProgramApplication>> HandleAsync(ApplyProgramCommand command, CancellationToken cancellationToken)
    {
        var access = await companies.GetAsync(command.CompanyId, cancellationToken);
        if (!access.IsSuccess) return access.Error;
        if (await programs.FindAsync(command.ProgramId, cancellationToken) is not { } program) return DistributionErrors.ProgramNotFound;
        if (!access.Value.Events.Any(item => item.Id == command.SipatId)) return DistributionErrors.TrainingNotPublished;
        return await days.ApplyDaysAsync(command.CompanyId, command.SipatId, program.Days, command.ProgramId,
            "learning.program.applied", "sipat_program", cancellationToken);
    }
}
