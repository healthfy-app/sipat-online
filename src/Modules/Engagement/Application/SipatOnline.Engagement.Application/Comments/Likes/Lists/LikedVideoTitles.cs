using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Engagement.Application.Comments.Moderation;
using SipatOnline.Learning.Contracts;

namespace SipatOnline.Engagement.Application.Comments.Likes.Lists;

/// <summary>The names of the videos of a page of a list, asked for once.</summary>
public sealed class LikedVideoTitles(IVideoCards videos)
{
    public async Task<Page<T>> PutAsync<T>(Page<T> page, CompanyScope scope, Func<T, string> reference, Func<T, string, T> with, CancellationToken cancellationToken)
    {
        if (page.Items.Count == 0) return page;
        var cards = await videos.OfAsync(page.Items.Select(reference).Distinct().ToArray(), scope.Companies, cancellationToken);
        return page with { Items = page.Items.Select(item => with(item, cards.GetValueOrDefault(reference(item))?.Title ?? CommentDeskWords.VideoGone)).ToArray() };
    }
}
