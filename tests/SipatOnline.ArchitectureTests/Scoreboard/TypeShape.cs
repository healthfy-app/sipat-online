using System.Reflection;

namespace SipatOnline.ArchitectureTests.Scoreboard;

/// <summary>The shape of the product's types, read from the SipatOnline assemblies built next to the tests.</summary>
internal static class TypeShape
{
    public const int MaxInterfaceMethods = 8;
    public const int MaxConstructorDependencies = 6;

    private static readonly Lazy<IReadOnlyList<Type>> Types = new(Load);

    /// <summary>Every type of every SipatOnline.*.dll that is not a test assembly, without compiler-generated ones.</summary>
    public static IReadOnlyList<Type> ProductTypes() => Types.Value;

    /// <summary>Interface → methods it declares (property and event accessors left out), only above eight.</summary>
    public static IReadOnlyDictionary<string, int> InterfaceMethods() =>
        ProductTypes()
            .Where(type => type.IsInterface)
            .Select(type => (Name: type.FullName!, Methods: type
                .GetMethods(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly)
                .Count(method => !method.IsSpecialName)))
            .Where(item => item.Methods > MaxInterfaceMethods)
            .ToDictionary(item => item.Name, item => item.Methods);

    /// <summary>
    /// Class → parameters of its longest public constructor, only for services and only above six. A service is a class
    /// that is not a record and takes an injected interface; a list handed over as data does not count as one.
    /// </summary>
    public static IReadOnlyDictionary<string, int> ConstructorDependencies() =>
        ProductTypes()
            .Where(type => type.IsClass && !type.IsAbstract && !IsRecord(type))
            .Select(type => (Name: type.FullName!, Parameters: type.GetConstructors().Select(constructor => constructor.GetParameters()).MaxBy(parameters => parameters.Length) ?? []))
            .Where(item => item.Parameters.Any(parameter => IsInjected(parameter.ParameterType)))
            .Where(item => item.Parameters.Length > MaxConstructorDependencies)
            .ToDictionary(item => item.Name, item => item.Parameters.Length);

    // The compiler gives every record a <Clone>$ method.
    private static bool IsRecord(Type type) => type.GetMethod("<Clone>$") is not null;

    private static bool IsInjected(Type type) => type.IsInterface && !typeof(System.Collections.IEnumerable).IsAssignableFrom(type);

    private static IReadOnlyList<Type> Load() =>
        Directory.EnumerateFiles(AppContext.BaseDirectory, "SipatOnline.*.dll")
            .Where(path => !Path.GetFileNameWithoutExtension(path).EndsWith("Tests", StringComparison.Ordinal))
            .Order(StringComparer.Ordinal)
            .Select(path => Assembly.Load(AssemblyName.GetAssemblyName(path)))
            .SelectMany(Loadable)
            .Where(type => type.FullName is not null && !type.FullName.Contains('<', StringComparison.Ordinal))
            .ToList();

    private static IEnumerable<Type> Loadable(Assembly assembly)
    {
        try
        {
            return assembly.GetTypes();
        }
        catch (ReflectionTypeLoadException exception)
        {
            return exception.Types.OfType<Type>();
        }
    }
}
