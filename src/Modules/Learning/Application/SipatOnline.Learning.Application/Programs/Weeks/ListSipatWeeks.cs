using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Learning.Application.Programs.Weeks;

/// <summary>Every company's training with its company and where it stands: Conteúdo lists them beside the models and says whose each is.</summary>
public sealed class ListSipatWeeks(IProgramQueries queries) : IUseCase<SipatWeeksQuery, IReadOnlyList<SipatWeekInfo>>
{
    public async Task<Result<IReadOnlyList<SipatWeekInfo>>> HandleAsync(SipatWeeksQuery command, CancellationToken cancellationToken) =>
        Result<IReadOnlyList<SipatWeekInfo>>.Success(await queries.WeeksAsync(cancellationToken));
}
