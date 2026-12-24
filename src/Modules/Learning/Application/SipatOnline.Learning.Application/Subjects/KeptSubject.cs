using SipatOnline.Learning.Domain.Catalog;

namespace SipatOnline.Learning.Application.Subjects;

/// <summary>The assunto of a name: a new one, or the one the list already had.</summary>
public sealed record KeptSubject(VideoSubject Subject, bool IsNew);
