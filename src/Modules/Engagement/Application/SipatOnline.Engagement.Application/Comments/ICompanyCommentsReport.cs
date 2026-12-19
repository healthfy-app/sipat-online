using SipatOnline.BuildingBlocks.Application;

namespace SipatOnline.Engagement.Application.Comments;

/// <summary>The comments of every company side by side, the ones with none too, by name.</summary>
public interface ICompanyCommentsReport
{
    Task<IReadOnlyList<CompanyComments>> ReadAsync(CompanyScope scope, CancellationToken cancellationToken);
}
