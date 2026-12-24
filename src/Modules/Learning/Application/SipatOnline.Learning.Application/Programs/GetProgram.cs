using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Domain.Programs;

namespace SipatOnline.Learning.Application.Programs;

/// <summary>The days of a training, as the plan of whoever asks has them.</summary>
public sealed class GetProgram(ProgramReading reading) : IUseCase<ProgramQuery, IReadOnlyList<ProgramDay>>
{
    public Task<Result<IReadOnlyList<ProgramDay>>> HandleAsync(ProgramQuery command, CancellationToken cancellationToken) =>
        reading.GetAsync(command.SipatId, cancellationToken);
}
