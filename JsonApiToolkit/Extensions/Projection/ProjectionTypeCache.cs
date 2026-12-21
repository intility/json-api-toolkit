using System.Linq.Expressions;
using System.Reflection;
using JsonApiToolkit.Mapping;

namespace JsonApiToolkit.Extensions.Projection;

/// <summary>
/// Caches generated projection types and their Select() expressions per (source type, field set).
/// Ensures the same field combination reuses the same runtime-generated type across requests.
/// </summary>
internal static class ProjectionTypeCache
{
    private static readonly Dictionary<
        string,
        (Type ProjectionType, LambdaExpression Expression)
    > _cache = new();
    private static readonly Lock _cacheLock = new();

    /// <summary>
    /// Returns a cached or newly generated (projectionType, expression) pair for the given
    /// source type and property set.
    /// </summary>
    internal static (Type ProjectionType, LambdaExpression Expression) GetOrCreate(
        Type sourceType,
        IReadOnlyList<PropertyInfo> sourceProperties
    )
    {
        string key = BuildCacheKey(sourceType, sourceProperties);

        lock (_cacheLock)
        {
            if (
                _cache.TryGetValue(
                    key,
                    out (Type ProjectionType, LambdaExpression Expression) cached
                )
            )
                return cached;

            (Type ProjectionType, LambdaExpression Expression) result =
                ProjectionExpressionBuilder.BuildProjection(sourceType, sourceProperties);
            _cache[key] = result;
            return result;
        }
    }

    // Sort by name so that {Name, Email} and {Email, Name} share the same cache entry.
    private static string BuildCacheKey(
        Type sourceType,
        IReadOnlyList<PropertyInfo> sourceProperties
    )
    {
        IEnumerable<string> sorted = sourceProperties
            .OrderBy(p => p.Name)
            .ThenBy(p => p.DeclaringType?.FullName)
            .Select(p =>
                $"{p.Name}:{p.PropertyType.FullName}:{p.DeclaringType?.FullName}:{EntityMapper.GetAttributeName(p)}"
            );

        return $"{sourceType.FullName}|{string.Join("|", sorted)}";
    }
}
