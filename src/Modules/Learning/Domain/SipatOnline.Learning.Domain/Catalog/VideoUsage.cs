namespace SipatOnline.Learning.Domain.Catalog;

/// <summary>Where a video is still used. It leaves the library only when nothing depends on it.</summary>
/// <param name="Themes">The trainings of the catalog that have it.</param>
/// <param name="Programs">The ready trainings that have it.</param>
/// <param name="DeliveredLessons">The lessons already delivered to companies that play it.</param>
public sealed record VideoUsage(int Themes, int Programs, int DeliveredLessons)
{
    public bool IsInUse => Themes > 0 || Programs > 0 || DeliveredLessons > 0;

    /// <summary>The places that still have it, in words.</summary>
    public string InWords()
    {
        var where = new List<string>();
        if (Themes > 0) where.Add(Themes == 1 ? "1 tema" : $"{Themes} temas");
        if (Programs > 0) where.Add(Programs == 1 ? "1 treinamento pronto" : $"{Programs} treinamentos prontos");
        if (DeliveredLessons > 0) where.Add("treinamentos já entregues a empresas");
        return string.Join(", ", where);
    }
}
