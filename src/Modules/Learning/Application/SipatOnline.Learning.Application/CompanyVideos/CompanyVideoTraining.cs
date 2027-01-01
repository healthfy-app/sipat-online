namespace SipatOnline.Learning.Application.CompanyVideos;

/// <summary>A training of the company that has one of its videos.</summary>
public sealed record CompanyVideoTraining(Guid Id, string Title, DateTimeOffset StartsAt, DateTimeOffset EndsAt);
