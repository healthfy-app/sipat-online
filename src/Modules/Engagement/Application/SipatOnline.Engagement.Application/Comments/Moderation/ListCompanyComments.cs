using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Engagement.Application.Comments.Moderation;

/// <summary>The operation sees every company at once, to know which one to open; the words are read inside each one.</summary>
public sealed class ListCompanyComments(ICompanyCommentsReport report) : IUseCase<CompanyCommentsQuery, IReadOnlyList<CompanyComments>>
{
    public async Task<Result<IReadOnlyList<CompanyComments>>> HandleAsync(CompanyCommentsQuery query, CancellationToken cancellationToken) =>
        Result<IReadOnlyList<CompanyComments>>.Success(await report.ReadAsync(cancellationToken));
}
