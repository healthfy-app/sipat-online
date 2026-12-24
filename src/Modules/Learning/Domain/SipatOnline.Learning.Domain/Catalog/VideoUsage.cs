namespace SipatOnline.Learning.Domain.Catalog;

/// <summary>Where a video is still used. It leaves the library only when nothing depends on it.</summary>
/// <param name="Trainings">The trainings that have it.</param>
/// <param name="DeliveredLessons">The lessons already delivered to companies that play it.</param>
public sealed record VideoUsage(int Trainings, int DeliveredLessons)
{
    public bool IsInUse => Trainings > 0 || DeliveredLessons > 0;
}
