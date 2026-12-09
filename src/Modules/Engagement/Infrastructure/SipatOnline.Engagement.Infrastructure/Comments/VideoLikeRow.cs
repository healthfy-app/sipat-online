using SipatOnline.Engagement.Infrastructure.Help;
using SipatOnline.Engagement.Infrastructure.Chat;
using SipatOnline.Infrastructure.Help;
using SipatOnline.Infrastructure.Comments;
using SipatOnline.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using SipatOnline.Infrastructure.Chat;
using SipatOnline.Learning.Application.Catalog;

namespace SipatOnline.Engagement.Infrastructure.Comments;

/// <summary>
/// A video in the operation's view. <paramref name="Likes"/>: in the period; <paramref name="Rate"/>: the part of who
/// ever watched it that liked it (all the time, whatever the period). <paramref name="Comments"/> are the comments
/// under the video; <paramref name="Feedbacks"/>, the feedbacks of the likes (the box after liking).
/// </summary>
public sealed record VideoLikeRow(string Reference, string Title, string? Picture, string? Frame, string Provider, int Likes, int Viewers, int Rate,
    int Comments, int Feedbacks, DateTimeOffset LastLikedAt, IReadOnlyList<VideoLikeCompany> Companies);
