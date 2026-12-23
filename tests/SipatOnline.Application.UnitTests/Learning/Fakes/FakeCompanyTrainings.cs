using SipatOnline.Learning.Application.CompanyTrainings;

namespace SipatOnline.Application.UnitTests.Learning.Fakes;

/// <summary>The trainings of the company of the test whoever asks sees, by their contents.</summary>
internal sealed class FakeCompanyTrainings : ICompanyTrainings
{
    public Dictionary<Guid, CompanyTraining> ByContent { get; } = [];

    /// <summary>Contents of trainings whoever asks does not see.</summary>
    public HashSet<Guid> Unseen { get; } = [];

    /// <summary>The games in a training of others.</summary>
    public HashSet<Guid> InOthers { get; } = [];

    public Task<CompanyTraining?> OfCourseAsync(Guid companyId, Guid courseId, CancellationToken cancellationToken) =>
        Task.FromResult(ByContent.GetValueOrDefault(courseId) is { } training && training.CompanyId == companyId ? training : null);

    public Task<Guid?> CourseOfAsync(Guid companyId, Guid sipatId, CancellationToken cancellationToken) =>
        Task.FromResult(ByContent.Where(item => item.Value.Id == sipatId && item.Value.CompanyId == companyId).Select(item => (Guid?)item.Key).SingleOrDefault());

    public Task<bool> IsContentAsync(Guid courseId, CancellationToken cancellationToken) =>
        Task.FromResult(ByContent.ContainsKey(courseId) || Unseen.Contains(courseId));

    public Task<bool> HasGameInOthersAsync(Guid companyId, Guid gameId, CancellationToken cancellationToken) => Task.FromResult(InOthers.Contains(gameId));
}
