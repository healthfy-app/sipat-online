using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Catalog;
using SipatOnline.Learning.Domain.Programs;

namespace SipatOnline.Learning.Application.SipatPrograms;

/// <summary>Changes a ready program. The companies that already received it keep theirs as it was.</summary>
public sealed class UpdateSipatProgram(CatalogAccess access, SipatProgramRules rules, ISipatProgramStore programs, AuditedChange changes)
    : IUseCase<UpdateSipatProgramCommand, SipatProgram>
{
    public async Task<Result<SipatProgram>> HandleAsync(UpdateSipatProgramCommand command, CancellationToken cancellationToken)
    {
        var clean = await rules.CleanAsync(command.Program, cancellationToken);
        if (!clean.IsSuccess) return clean.Error;
        if (await programs.FindAsync(command.ProgramId, cancellationToken) is not { } existing) return SipatProgramErrors.NotFound;

        var program = existing with { Title = clean.Value.Title, Days = clean.Value.Days };
        return await changes.RunAsync(
            async token => await programs.UpdateAsync(program, token) ? Result<SipatProgram>.Success(program) : SipatProgramErrors.NotFound,
            _ => access.Line("learning.program.updated", "sipat_program", program.Id),
            cancellationToken);
    }
}
