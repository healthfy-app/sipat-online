namespace SipatOnline.Learning.Application.Catalog;

/// <summary>
/// The catalog is the operation's. A company's route that checked what it asks (its training, its plan, its videos, its
/// games) lets in, for that request alone, that one thing: a permission on one id. Each service method asks for the
/// permission and the id it acts on, so a grant for one training, video or game opens nothing else.
/// </summary>
public sealed class CatalogAccessGrant
{
    private readonly HashSet<(CatalogPermission What, Guid On)> granted = [];

    public void Grant(CatalogPermission what, Guid on) => granted.Add((what, on));

    /// <summary>Whether the request was let in to <paramref name="what"/> on <paramref name="on"/> (nothing, when no id).</summary>
    public bool Covers(CatalogPermission what, Guid? on) => on is { } id && granted.Contains((what, id));
}
