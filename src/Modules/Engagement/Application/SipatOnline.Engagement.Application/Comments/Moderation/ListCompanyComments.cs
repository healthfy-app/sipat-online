using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Engagement.Domain.Comments;

namespace SipatOnline.Engagement.Application.Comments.Moderation;

/// <summary>
/// Every company of who asks at once (the operation's, or a partner's), to know which one to open; the words are read
/// inside each one.
/// </summary>
public sealed class ListCompanyComments(ICompanyAudience audience, ICompanyCommentsReport report) : IUseCase<CompanyCommentsQuery, IReadOnlyList<CompanyComments>>
{
    public async Task<Result<IReadOnlyList<CompanyComments>>> HandleAsync(CompanyCommentsQuery query, CancellationToken cancellationToken) =>
        await audience.ScopeAsync(cancellationToken) is { } scope
            ? Result<IReadOnlyList<CompanyComments>>.Success(await report.ReadAsync(scope, cancellationToken))
            : Result<IReadOnlyList<CompanyComments>>.Failure(CommentErrors.NoCompanies);
}
