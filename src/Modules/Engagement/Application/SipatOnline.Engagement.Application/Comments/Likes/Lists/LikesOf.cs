namespace SipatOnline.Engagement.Application.Comments.Likes.Lists;

/// <summary>
/// Whose likes are asked for: the ones of the company the request is in or, on a page of many companies, the ones of
/// every company the one asking reads, or of one of them.
/// </summary>
/// <param name="Inside">The company of the request, whatever <paramref name="Company"/> says.</param>
public sealed record LikesOf(bool Inside, Guid? Company)
{
    public static LikesOf ThisCompany { get; } = new(true, null);

    public static LikesOf Companies(Guid? only) => new(false, only);
}
