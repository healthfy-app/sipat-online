using System.Globalization;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application;
using SipatOnline.Learning.Application.Catalog;
using SipatOnline.Learning.Domain.Assignments;
using SipatOnline.Learning.Domain.Tracks;
using SipatOnline.Sipats.Domain.Sipats;

namespace SipatOnline.Infrastructure.Learning;

public sealed class ProgramApplying(CompanyLearningAccess companies, ISipatProgramStore programs, DayDelivery days)
{
    /// <summary>
    /// Applies a whole program to a company's SIPAT: each day becomes one track made of the videos picked for
    /// it, with the day's games delivered after the last video. Applying again is safe: every day takes the program's
    /// current content, and in a day with progress nothing anyone did is lost.
    /// </summary>
    public async Task<Result<ProgramApplication>> ApplyProgramAsync(Guid tenantId, Guid sipatId, Guid programId, CancellationToken token)
    {
        var access = await companies.GetAsync(tenantId, token);
        if (!access.IsSuccess) return Result<ProgramApplication>.Failure(access.Error);
        var program = await programs.FindAsync(programId, token);
        if (program is null) return DistributionErrors.Failure<ProgramApplication>("learning.program_not_found", "O programa não foi encontrado.");
        if (!access.Value.Events.Any(item => item.Id == sipatId))
            return DistributionErrors.Failure<ProgramApplication>("learning.sipat_not_found", "Escolha um treinamento publicado desta empresa.");
        return await days.ApplyDaysAsync(tenantId, sipatId, program.Days, programId, "learning.program.applied", "sipat_program", token);
    }
}
