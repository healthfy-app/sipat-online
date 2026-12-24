namespace SipatOnline.Learning.Domain.Catalog;

/// <summary>Where a video is still used. It leaves the library only when nothing depends on it.</summary>
/// <param name="Trainings">The trainings that have it.</param>
/// <param name="DeliveredLessons">The lessons already delivered to companies that play it.</param>
public sealed record VideoUsage(int Trainings, int DeliveredLessons)
{
    public bool IsInUse => Trainings > 0 || DeliveredLessons > 0;

    /// <summary>The places that still have it, in words.</summary>
    public string InWords()
    {
        var where = new List<string>();
        if (Trainings > 0) where.Add(Trainings == 1 ? "1 treinamento" : $"{Trainings} treinamentos");
        if (DeliveredLessons > 0) where.Add("treinamentos já entregues a empresas");
        return string.Join(", ", where);
    }
}
