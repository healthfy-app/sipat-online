using System.Text.Json;
using System.Text.Json.Serialization;

namespace SipatOnline.Application.UnitTests;

/// <summary>The cases of tests/shared, which the screens' tests read too: a rule counted on both sides cannot drift apart.</summary>
internal static class SharedCases
{
    private static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web) { Converters = { new JsonStringEnumConverter() } };

    public static IReadOnlyDictionary<string, T> Read<T>(string file, Func<T, string> name) =>
        JsonSerializer.Deserialize<IReadOnlyList<T>>(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "shared", file)), Options)!
            .ToDictionary(name);
}
