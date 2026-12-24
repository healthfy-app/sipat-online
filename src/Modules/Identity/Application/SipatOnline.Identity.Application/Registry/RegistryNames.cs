using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Domain.Registry;

namespace SipatOnline.Identity.Application.Registry;

/// <summary>The names pasted in a list, one per line.</summary>
public static class RegistryNames
{
    /// <summary>Each name once, in the order they came; the empty lines are skipped. One that cannot be kept refuses them all.</summary>
    public static Result<IReadOnlyList<RegistryName>> Read(IReadOnlyList<string>? typed)
    {
        var names = new List<RegistryName>();
        foreach (var line in (typed ?? []).Where(line => !string.IsNullOrWhiteSpace(line)))
        {
            var name = RegistryName.Create(line);
            if (!name.IsSuccess) return name.Error;
            names.Add(name.Value);
        }

        return Result<IReadOnlyList<RegistryName>>.Success(names.DistinctBy(name => name.Key).ToArray());
    }
}
