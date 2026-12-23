using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Catalog;
using SipatOnline.Learning.Domain.Programs;

namespace SipatOnline.Learning.Application.SipatPrograms;

/// <summary>Keeps a new ready program.</summary>
public sealed class CreateSipatProgram(CatalogAccess access, SipatProgramRules rules, ISipatProgramStore programs, AuditedChange changes)
    : IUseCase<CreateSipatProgramCommand, SipatProgram>
{
    public async Task<Result<SipatProgram>> HandleAsync(CreateSipatProgramCommand command, CancellationToken cancellationToken)
    {
        var clean = await rules.CleanAsync(command.Program, cancellationToken);
        if (!clean.IsSuccess) return clean.Error;

        var program = new SipatProgram(Guid.NewGuid(), clean.Value.Title, clean.Value.Days, access.Now);
        return await changes.RunAsync(
            async token =>
            {
                await programs.AddAsync(program, token);
                return Result<SipatProgram>.Success(program);
            },
            _ => access.Line("learning.program.created", "sipat_program", program.Id),
            cancellationToken);
    }
}
