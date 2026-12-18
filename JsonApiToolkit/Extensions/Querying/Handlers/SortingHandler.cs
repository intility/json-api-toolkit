using System.Linq.Expressions;
using System.Reflection;
using JsonApiToolkit.Helpers;
using JsonApiToolkit.Mapping;
using JsonApiToolkit.Models.Errors;
using JsonApiToolkit.Models.Querying;
using Microsoft.Extensions.Logging;

namespace JsonApiToolkit.Extensions.Querying;

/// <summary>
/// Applies JSON:API sorting to IQueryable sources.
/// Supports multiple fields with OrderBy/ThenBy chaining.
/// </summary>
public static class SortingHandler
{
    /// <summary>
    /// Applies sort parameters (supports multiple fields in priority order).
    /// </summary>
    public static IQueryable<T> ApplySorting<T>(
        this IQueryable<T> query,
        List<SortParameter> sortParameters,
        ILogger? logger = null,
        bool strictValidation = false
    )
    {
        if (sortParameters == null || sortParameters.Count == 0)
            return query;

        IOrderedQueryable<T>? orderedQuery = null;
        Type entityType = typeof(T);

        for (int i = 0; i < sortParameters.Count; i++)
        {
            SortParameter sortParam = sortParameters[i];
            PropertyInfo? property = QueryHelpers.GetPropertyByJsonName(
                entityType,
                sortParam.Field
            );

            if (property == null)
            {
                if (strictValidation)
                    throw JsonApiErrors.InvalidSortField(sortParam.Field, entityType);

                logger?.LogWarning(
                    "Sort field '{Field}' not found on {EntityType}, ignored",
                    sortParam.Field,
                    entityType.Name
                );
                continue;
            }

            ParameterExpression parameter = Expression.Parameter(entityType, "x");
            MemberExpression propertyAccess = Expression.Property(parameter, property);
            LambdaExpression lambda = Expression.Lambda(propertyAccess, parameter);

            string methodName;

            // Use OrderBy for the first valid sort field, ThenBy for subsequent ones
            if (orderedQuery == null)
            {
                methodName = sortParam.IsDescending ? "OrderByDescending" : "OrderBy";
                var orderMethod = ReflectionMethodCache.GetQueryableOrderingMethod(
                    methodName,
                    entityType,
                    property.PropertyType
                );
                orderedQuery = (IOrderedQueryable<T>?)orderMethod.Invoke(null, [query, lambda]);
            }
            else
            {
                methodName = sortParam.IsDescending ? "ThenByDescending" : "ThenBy";
                var thenMethod = ReflectionMethodCache.GetQueryableOrderingMethod(
                    methodName,
                    entityType,
                    property.PropertyType
                );
                orderedQuery = (IOrderedQueryable<T>?)
                    thenMethod.Invoke(null, [orderedQuery, lambda]);
            }
        }

        return orderedQuery ?? query;
    }

    /// <summary>
    /// Returns the sort parameters with the resource id appended as the final sort key.
    /// A unique last key gives pages a deterministic order when earlier keys have ties,
    /// and keeps EF Core split queries correlated. Returns a sort by the id when no sort
    /// was requested. The id resolves the same way as for serialization, so
    /// "{TypeName}Id" and "*Id" properties are used. The id inherits the direction of the
    /// last valid sort key so database indexes stay usable for descending sorts.
    /// </summary>
    public static List<SortParameter> WithIdTieBreaker<T>(List<SortParameter>? sortParameters)
    {
        PropertyInfo? idProperty = EntityMapper.GetIdProperty(typeof(T));

        if (idProperty == null)
            return sortParameters ?? [];

        bool alreadySortsById =
            sortParameters?.Any(s =>
                QueryHelpers.GetPropertyByJsonName(typeof(T), s.Field) == idProperty
            ) == true;
        if (alreadySortsById)
            return sortParameters!;

        SortParameter? lastValidSort = sortParameters?.LastOrDefault(s =>
            QueryHelpers.GetPropertyByJsonName(typeof(T), s.Field) != null
        );

        var withTieBreaker = new List<SortParameter>(sortParameters ?? [])
        {
            new() { Field = idProperty.Name, IsDescending = lastValidSort?.IsDescending == true },
        };
        return withTieBreaker;
    }
}
