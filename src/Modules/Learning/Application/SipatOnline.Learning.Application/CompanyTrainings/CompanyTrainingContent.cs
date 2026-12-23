using SipatOnline.Learning.Domain.Catalog;

namespace SipatOnline.Learning.Application.CompanyTrainings;

/// <summary>A company's training as the video editor opens it.</summary>
/// <param name="UnavailableVideoIds">Its videos the company can no longer use (made private to another company, or out of its plan): the editor says so.</param>
public sealed record CompanyTrainingContent(PlatformCourse Course, OpenTraining Open, IReadOnlyList<Guid> UnavailableVideoIds);
