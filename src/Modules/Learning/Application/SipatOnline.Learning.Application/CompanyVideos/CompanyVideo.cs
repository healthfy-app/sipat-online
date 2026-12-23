using SipatOnline.Learning.Domain.Catalog;

namespace SipatOnline.Learning.Application.CompanyVideos;

/// <summary>One of the company's own videos.</summary>
/// <param name="Trainings">The titles of the trainings that have it, of the ones whoever asks sees.</param>
public sealed record CompanyVideo(PlatformCourseVideo Video, IReadOnlyList<string> Trainings);
