using System.Linq.Expressions;
using System.Reflection;
using JsonApiToolkit.Mapping;

namespace JsonApiToolkit.Extensions.Projection;

/// <summary>
/// Builds LINQ MemberInitExpression trees for EF Core Select() projections.
/// </summary>
internal static class ProjectionExpressionBuilder
{
    private sealed record ProjectionProperty(
        string Name,
        Type PropertyType,
        string JsonPropertyName,
        IReadOnlyList<PropertyInfo> SourceProperties
    );

    /// <summary>
    /// Builds a projection type and a lambda expression: <c>entity => new ProjectionType { Prop1 = ... }</c>.
    /// Properties with the same JSON:API attribute name share one projection property.
    /// </summary>
    internal static (Type ProjectionType, LambdaExpression Expression) BuildProjection(
        Type sourceType,
        IReadOnlyList<PropertyInfo> sourceProperties
    )
    {
        List<ProjectionProperty> properties = GroupProperties(sourceType, sourceProperties);

        Type projectionType = DynamicTypeBuilder.Build(
            properties.Select(p => (p.Name, p.PropertyType, (string?)p.JsonPropertyName))
        );

        ParameterExpression param = Expression.Parameter(sourceType, "e");

        MemberBinding[] bindings =
        [
            .. properties.Select(property =>
            {
                PropertyInfo projProp = projectionType.GetProperty(property.Name)
                    ?? throw new InvalidOperationException(
                        $"Projection type '{projectionType.Name}' is missing property '{property.Name}'. "
                            + "This indicates a bug in ProjectionExpressionBuilder: the generated type should have all requested properties."
                    );

                return (MemberBinding)
                    Expression.Bind(projProp, BuildSourceAccess(param, sourceType, property));
            }),
        ];

        MemberInitExpression memberInit = Expression.MemberInit(
            Expression.New(projectionType),
            bindings
        );

        return (projectionType, Expression.Lambda(memberInit, param));
    }

    private static List<ProjectionProperty> GroupProperties(
        Type sourceType,
        IReadOnlyList<PropertyInfo> sourceProperties
    )
    {
        var groups = new List<ProjectionProperty>();
        var usedNames = new HashSet<string>(StringComparer.Ordinal);

        foreach (
            IGrouping<string, PropertyInfo> group in sourceProperties.GroupBy(
                p => EntityMapper.GetAttributeName(p),
                StringComparer.Ordinal
            )
        )
        {
            List<PropertyInfo> properties = [.. group.DistinctBy(p => (p.DeclaringType, p.Name))];
            string name = MakeUniqueName(properties[0].Name, usedNames);
            Type propertyType = ResolvePropertyType(sourceType, properties);
            groups.Add(new ProjectionProperty(name, propertyType, group.Key, properties));
        }

        return groups;
    }

    private static string MakeUniqueName(string preferredName, HashSet<string> usedNames)
    {
        string name = preferredName;
        int suffix = 2;
        while (!usedNames.Add(name))
            name = $"{preferredName}_{suffix++}";

        return name;
    }

    private static Type ResolvePropertyType(Type sourceType, List<PropertyInfo> properties)
    {
        Type[] distinctTypes = properties.Select(p => p.PropertyType).Distinct().ToArray();
        Type propertyType = distinctTypes.Length == 1 ? distinctTypes[0] : typeof(object);

        bool requiresGuard = properties.Any(p =>
            p.DeclaringType != null && !p.DeclaringType.IsAssignableFrom(sourceType)
        );
        if (
            requiresGuard
            && propertyType.IsValueType
            && Nullable.GetUnderlyingType(propertyType) == null
        )
            propertyType = typeof(Nullable<>).MakeGenericType(propertyType);

        return propertyType;
    }

    private static Expression BuildSourceAccess(
        Expression param,
        Type sourceType,
        ProjectionProperty property
    )
    {
        List<PropertyInfo> directProperties =
        [
            .. property.SourceProperties.Where(p =>
                p.DeclaringType == null || p.DeclaringType.IsAssignableFrom(sourceType)
            ),
        ];

        Expression result =
            directProperties.Count > 0
                ? ConvertTo(Expression.Property(param, directProperties[0]), property.PropertyType)
                : Expression.Default(property.PropertyType);

        foreach (
            PropertyInfo derivedProperty in property
                .SourceProperties.Where(p =>
                    p.DeclaringType != null && !p.DeclaringType.IsAssignableFrom(sourceType)
                )
                .Reverse()
        )
        {
            Type declaringType = derivedProperty.DeclaringType!;
            Expression value = ConvertTo(
                Expression.Property(Expression.Convert(param, declaringType), derivedProperty),
                property.PropertyType
            );
            // A hierarchy query can return a different subtype, so guard the cast.
            result = Expression.Condition(Expression.TypeIs(param, declaringType), value, result);
        }

        return result;
    }

    private static Expression ConvertTo(Expression expression, Type targetType) =>
        expression.Type == targetType ? expression : Expression.Convert(expression, targetType);
}
