using System.Reflection;
using System.Runtime.CompilerServices;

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

    /// <summary>Class → what it depends on, only above six.</summary>
    public static IReadOnlyDictionary<string, int> ConstructorDependencies() =>
        ProductTypes()
            .Select(type => (Name: type.FullName!, Dependencies: DependenciesOf(type)))
            .Where(item => item.Dependencies > MaxConstructorDependencies)
            .ToDictionary(item => item.Name, item => item.Dependencies);

    /// <summary>What anybody may change in an object of a domain after it was made; an <c>init</c> is part of making it.</summary>
    public static IReadOnlyList<string> OpenProperties(IEnumerable<Type> domain) =>
        domain
            .SelectMany(type => type.GetProperties(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly))
            .Where(property => property.SetMethod is { IsPublic: true } set && !set.ReturnParameter.GetRequiredCustomModifiers().Contains(typeof(IsExternalInit)))
            .Select(property => $"{property.DeclaringType!.FullName}.{property.Name}")
            .Order(StringComparer.Ordinal)
            .ToList();

    /// <summary>
    /// The parameters of the longest public constructor of a service, and none for anything else. A service is a class
    /// that is not a record and takes an injected interface; a list handed over as data does not count as one.
    /// </summary>
    public static int DependenciesOf(Type type)
    {
        if (!type.IsClass || type.IsAbstract || IsRecord(type)) return 0;
        var parameters = type.GetConstructors().Select(constructor => constructor.GetParameters()).MaxBy(item => item.Length) ?? [];
        return parameters.Any(parameter => IsInjected(parameter.ParameterType)) ? parameters.Length : 0;
    }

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
