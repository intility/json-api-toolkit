using System.Reflection;
using System.Reflection.Emit;
using System.Text.Json.Serialization;

namespace JsonApiToolkit.Extensions.Projection;

/// <summary>
/// Generates concrete projection types at runtime using Reflection.Emit.
/// EF Core requires a concrete type to translate Select() expressions to SQL.
/// </summary>
internal static class DynamicTypeBuilder
{
    private static readonly AssemblyBuilder _assemblyBuilder;
    private static readonly ModuleBuilder _moduleBuilder;
    private static readonly Lock _buildLock = new();
    private static int _typeCounter;

    static DynamicTypeBuilder()
    {
        var assemblyName = new AssemblyName("JsonApiToolkit.Projections");
        _assemblyBuilder = AssemblyBuilder.DefineDynamicAssembly(
            assemblyName,
            AssemblyBuilderAccess.Run
        );
        _moduleBuilder = _assemblyBuilder.DefineDynamicModule("MainModule");
    }

    /// <summary>
    /// Builds a new public class with the specified properties (each with a public getter and setter).
    /// </summary>
    internal static Type Build(IEnumerable<(string Name, Type PropertyType)> properties) =>
        Build(properties.Select(p => (p.Name, p.PropertyType, (string?)null)));

    /// <summary>
    /// Builds a new public class with the specified properties (each with a public getter and setter).
    /// Each property with a non-null <c>JsonPropertyName</c> gets a <see cref="JsonPropertyNameAttribute"/>.
    /// </summary>
    internal static Type Build(
        IEnumerable<(string Name, Type PropertyType, string? JsonPropertyName)> properties
    )
    {
        // ModuleBuilder is not thread-safe; serialize type creation
        lock (_buildLock)
        {
            int id = ++_typeCounter;
            string typeName = $"JsonApiProjection_{id}";

            TypeBuilder typeBuilder = _moduleBuilder.DefineType(
                typeName,
                TypeAttributes.Public
                    | TypeAttributes.Class
                    | TypeAttributes.AutoLayout
                    | TypeAttributes.AnsiClass
                    | TypeAttributes.BeforeFieldInit
            );

            foreach ((string? name, Type? propertyType, string? jsonPropertyName) in properties)
            {
                FieldBuilder field = typeBuilder.DefineField(
                    $"_backingField_{name}",
                    propertyType,
                    FieldAttributes.Private
                );

                PropertyBuilder property = typeBuilder.DefineProperty(
                    name,
                    PropertyAttributes.None,
                    propertyType,
                    null
                );

                MethodAttributes accessorAttributes =
                    MethodAttributes.Public
                    | MethodAttributes.SpecialName
                    | MethodAttributes.HideBySig;

                MethodBuilder getter = typeBuilder.DefineMethod(
                    $"get_{name}",
                    accessorAttributes,
                    propertyType,
                    Type.EmptyTypes
                );
                ILGenerator getIL = getter.GetILGenerator();
                getIL.Emit(OpCodes.Ldarg_0);
                getIL.Emit(OpCodes.Ldfld, field);
                getIL.Emit(OpCodes.Ret);
                property.SetGetMethod(getter);

                MethodBuilder setter = typeBuilder.DefineMethod(
                    $"set_{name}",
                    accessorAttributes,
                    null,
                    [propertyType]
                );
                ILGenerator setIL = setter.GetILGenerator();
                setIL.Emit(OpCodes.Ldarg_0);
                setIL.Emit(OpCodes.Ldarg_1);
                setIL.Emit(OpCodes.Stfld, field);
                setIL.Emit(OpCodes.Ret);
                property.SetSetMethod(setter);

                if (jsonPropertyName != null)
                {
                    property.SetCustomAttribute(
                        new CustomAttributeBuilder(
                            typeof(JsonPropertyNameAttribute).GetConstructor([typeof(string)])!,
                            [jsonPropertyName]
                        )
                    );
                }
            }

            return typeBuilder.CreateType()!;
        }
    }
}
