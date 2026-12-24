using SipatOnline.Engagement.Domain.Text;

namespace SipatOnline.Engagement.Application.Comments.Likes;

/// <summary>The names of the companies and the people of a report. One that is not there any more is said to be gone.</summary>
public sealed record SpokenNames(IReadOnlyDictionary<Guid, string> Companies, IReadOnlyDictionary<Guid, string> People)
{
    public string Company(Guid id) => Companies.GetValueOrDefault(id, "Empresa removida");

    /// <summary>Who wrote it: the operation is never named.</summary>
    public string Person(Guid id, bool fromOperation = false) => fromOperation ? SpeakerNames.Operation : People.GetValueOrDefault(id, "Pessoa removida");
}
