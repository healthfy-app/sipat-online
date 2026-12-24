namespace SipatOnline.Learning.Application.CompanyVideos;

/// <param name="Add">The companies the videos are given to.</param>
/// <param name="Remove">The companies they are taken from.</param>
public sealed record ChangeVideosCompaniesCommand(IReadOnlyList<Guid>? VideoIds, IReadOnlyList<Guid>? Add, IReadOnlyList<Guid>? Remove);
