using System.Security.Cryptography;
using System.Text;
using SipatOnline.Learning.Domain.Games;

namespace SipatOnline.DevelopmentData.Demo;

/// <summary>The ids of the demonstration, each made of what it names: the same on every machine and every time it runs.</summary>
internal static class DemoIds
{
    public static Guid Company(string key) => Of($"demo-company:{key}");

    public static Guid Sipat(Guid companyId) => Of($"demo-sipat:{companyId:N}");

    public static Guid FireTraining(Guid companyId) => Of($"demo-fire:{companyId:N}");

    public static Guid Course(DemoCourse course) => Of($"demo-course:{course.Option}:{course.Title}");

    public static Guid Track(Guid companyId, DemoCourse course) => Of($"demo-track:{companyId:N}:{course.Option}:{course.Title}");

    public static Guid Game(GamificationGameType type) => Of($"demo-game:{type}");

    public static Guid VideoCheckpoint { get; } = Of("demo-video-checkpoint");

    private static Guid Of(string name) => new(SHA256.HashData(Encoding.UTF8.GetBytes(name)).AsSpan(0, 16));
}
