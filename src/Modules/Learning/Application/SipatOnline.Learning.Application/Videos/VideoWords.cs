using SipatOnline.Learning.Domain.Catalog;

namespace SipatOnline.Learning.Application.Videos;

/// <summary>What is said of a video of the library.</summary>
public static class VideoWords
{
    /// <summary>The places that still have it: "3 treinamentos, treinamentos já entregues a empresas".</summary>
    public static string Places(VideoUsage usage)
    {
        var where = new List<string>();
        if (usage.Trainings > 0) where.Add(usage.Trainings == 1 ? "1 treinamento" : $"{usage.Trainings} treinamentos");
        if (usage.DeliveredLessons > 0) where.Add("treinamentos já entregues a empresas");
        return string.Join(", ", where);
    }
}
