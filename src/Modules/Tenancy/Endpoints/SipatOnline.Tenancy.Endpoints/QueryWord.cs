namespace SipatOnline.Tenancy.Endpoints;

/// <summary>A word of the address that stands for one of a few choices. One it does not know filters nothing.</summary>
internal static class QueryWord
{
    public static T? Of<T>(string? text) where T : struct, Enum =>
        Enum.TryParse<T>(text, ignoreCase: true, out var found) && Enum.IsDefined(found) ? found : null;
}
