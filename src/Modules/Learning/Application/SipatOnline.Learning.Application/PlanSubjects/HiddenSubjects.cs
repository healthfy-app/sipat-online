namespace SipatOnline.Learning.Application.PlanSubjects;

/// <summary>
/// The assuntos a company cannot use: the ones its plan leaves out, the ones of other companies, and its own when its
/// plan does not include internal videos. Its own assuntos are not subject to the plan's list: only to Diamante.
/// </summary>
public static class HiddenSubjects
{
    public static IReadOnlySet<Guid> Of(
        Guid companyId, bool internalVideos, IReadOnlySet<Guid> excluded, IReadOnlyDictionary<Guid, Guid> owners)
    {
        var hidden = owners.Where(subject => subject.Value != companyId || !internalVideos).Select(subject => subject.Key).ToHashSet();
        hidden.UnionWith(excluded.Where(subject => !owners.TryGetValue(subject, out var owner) || owner != companyId));
        return hidden;
    }
}
