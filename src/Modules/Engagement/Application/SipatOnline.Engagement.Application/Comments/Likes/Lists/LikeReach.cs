using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Engagement.Domain.Comments;

namespace SipatOnline.Engagement.Application.Comments.Likes.Lists;

/// <summary>The companies whose likes the one asking reads, by the numbers or by the names.</summary>
public sealed class LikeReach(CommentAccess access, ICompanyAudience audience)
{
    public async Task<Result<CompanyScope>> OfAsync(LikesOf whose, CancellationToken cancellationToken)
    {
        if (!whose.Inside)
            return await audience.ScopeAsync(cancellationToken) is { } scope ? Result<CompanyScope>.Success(scope.Narrow(whose.Company)) : CommentErrors.NoCompanies;
        var viewer = await access.ViewerAsync(cancellationToken);
        if (!viewer.IsSuccess) return viewer.Error;
        // the likes are of the whole company: a coordinator, who reaches only their units, does not read them
        return viewer.Value.Reach.WholeCompany ? Result<CompanyScope>.Success(CompanyScope.Of(viewer.Value.Tenant)) : CommentErrors.AdministratorReadsLikes;
    }
}
