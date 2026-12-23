using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Games;

namespace SipatOnline.Learning.Application.CompanyGames;

/// <summary>The games the company may put in its trainings; none on a plan without quizzes.</summary>
public sealed class ListCompanyGames(CompanyGameLibrary library) : IUseCase<ListCompanyGamesQuery, IReadOnlyList<LibraryGameModule>>
{
    public async Task<Result<IReadOnlyList<LibraryGameModule>>> HandleAsync(ListCompanyGamesQuery query, CancellationToken cancellationToken) =>
        Result<IReadOnlyList<LibraryGameModule>>.Success(await library.ListAsync(cancellationToken));
}
