using System.Collections.Concurrent;
using System.Reflection;
using JsonApiToolkit.Mapping;

namespace JsonApiToolkit.Extensions.Projection;

/// <summary>
/// Determines which source properties should be included in a database projection.
/// Projection is only applied when no includes are active, so only scalar attributes
/// (plus the ID) are ever projected.
/// </summary>
internal static class ProjectionPropertySelector
{
    private static readonly ConcurrentDictionary<Type, IReadOnlyList<Type>> _derivedTypesCache =
        new();
    private static readonly ConcurrentDictionary<Assembly, Type[]> _assemblyTypesCache = new();

    /// <summary>
    /// Returns the properties from <paramref name="sourceType"/> and its derived types to project into.
    /// Always includes the ID property, plus the scalar attributes requested via
    /// <c>fields[type]</c>.
    /// </summary>
    /// <param name="sourceType">The entity type being projected.</param>
    /// <param name="requestedFieldsCamelCase">Field names from <c>fields[type]</c> (camelCase).</param>
    internal static IReadOnlyList<PropertyInfo> Determine(
        Type sourceType,
        List<string> requestedFieldsCamelCase
    )
    {
        var result = new List<PropertyInfo>();

        // ID property is always required for JSON:API resource objects
        PropertyInfo? idProp = EntityMapper.GetIdProperty(sourceType);
        if (idProp != null)
            result.Add(idProp);

        // Scalar attribute properties filtered to what the client requested
        var fieldSet = new HashSet<string>(
            requestedFieldsCamelCase,
            StringComparer.OrdinalIgnoreCase
        );
        var seenProperties = new HashSet<(Type? DeclaringType, string Name)>();
        result.AddRange(
            EnumerateAttributeProperties(sourceType)
                .Where(prop => fieldSet.Contains(EntityMapper.GetAttributeName(prop)))
                .Where(prop => seenProperties.Add((prop.DeclaringType, prop.Name)))
        );

        return result;
    }

    private static IEnumerable<PropertyInfo> EnumerateAttributeProperties(Type sourceType)
    {
        foreach (PropertyInfo prop in EntityMapper.GetAttributeProperties(sourceType))
            yield return prop;

        foreach (Type derivedType in GetDerivedTypes(sourceType))
        {
            foreach (PropertyInfo prop in EntityMapper.GetAttributeProperties(derivedType))
                yield return prop;
        }
    }

    private static IReadOnlyList<Type> GetDerivedTypes(Type sourceType) =>
        _derivedTypesCache.GetOrAdd(sourceType, static baseType =>
        {
            if (baseType.IsSealed)
                return [];

            var derivedTypes = new List<Type>();
            IEnumerable<Assembly> assemblies = AppDomain
                .CurrentDomain.GetAssemblies()
                .Where(assembly => !assembly.IsDynamic);
            foreach (Assembly assembly in assemblies)
            {
                IEnumerable<Type> types = GetAssemblyTypes(assembly)
                    .Where(type =>
                        type != baseType
                        && !type.ContainsGenericParameters
                        && baseType.IsAssignableFrom(type)
                    );
                foreach (Type type in types)
                    derivedTypes.Add(type);
            }

            derivedTypes.Sort((a, b) => string.CompareOrdinal(a.FullName, b.FullName));
            return derivedTypes;
        });

    private static Type[] GetAssemblyTypes(Assembly assembly) =>
        _assemblyTypesCache.GetOrAdd(assembly, static a =>
        {
            try
            {
                return a.GetTypes();
            }
            catch (ReflectionTypeLoadException ex)
            {
                return [.. ex.Types.OfType<Type>()];
            }
        });
}
