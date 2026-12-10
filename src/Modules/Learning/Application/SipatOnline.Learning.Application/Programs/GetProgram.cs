using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Catalog;

namespace SipatOnline.Learning.Application.Programs;

public sealed class GetProgram(ProgramReading reading) : IUseCase<ProgramQuery, IReadOnlyList<ProgramDay>>
{
    public Task<Result<IReadOnlyList<ProgramDay>>> HandleAsync(ProgramQuery command, CancellationToken cancellationToken) =>
        reading.GetAsync(command.SipatId, cancellationToken);
}
