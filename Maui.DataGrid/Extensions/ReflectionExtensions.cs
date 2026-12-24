namespace Maui.DataGrid.Extensions;

using System;
using System.Collections.Concurrent;
using System.Diagnostics.CodeAnalysis;
using System.Reflection;
using System.Runtime.CompilerServices;

internal static class ReflectionExtensions
{
    private const char PropertyOfOp = '.';

    // Keyed weakly by Type so that collectible types (e.g. from unloadable AssemblyLoadContexts
    // or runtime-generated types) and their cached property lookups can be reclaimed by the GC once
    // the type is no longer referenced elsewhere, instead of being pinned for the process lifetime.
    private static readonly ConditionalWeakTable<Type, ConcurrentDictionary<string, PropertyInfo?>> PropertyCache = [];

    [UnconditionalSuppressMessage("Trimming", "IL2075", Justification = "Reflection is required here.")]
    public static object? GetValueByPath(this object obj, string path)
    {
        if (obj == null || string.IsNullOrWhiteSpace(path))
        {
            return null;
        }

        var result = obj;

        foreach (var token in path.Split(PropertyOfOp))
        {
            // Resolve each token against the runtime type of the current value so that
            // polymorphic models (intermediate members declared as object/interface/base
            // types) still resolve derived properties. Caching per (runtime type, token)
            // keeps reflection lookups cheap without baking in declared-type semantics.
            var type = result.GetType();
            var propertiesByName = PropertyCache.GetValue(type, static _ => new ConcurrentDictionary<string, PropertyInfo?>());

            if (!propertiesByName.TryGetValue(token, out var property))
            {
                property = ResolveProperty(type, token);
                propertiesByName[token] = property;
            }

            result = property?.GetValue(result);

            if (result == null)
            {
                return null;
            }
        }

        return result;
    }

    /// <summary>
    /// Como <see cref="GetValueByPath"/>, pero distingue una propiedad inexistente de un valor nulo.
    /// </summary>
    [UnconditionalSuppressMessage("Trimming", "IL2075", Justification = "Reflection is required here.")]
    public static bool TryGetValueByPath(this object obj, string path, out object? value)
    {
        value = null;

        if (string.IsNullOrWhiteSpace(path))
        {
            return false;
        }

        object? result = obj;

        foreach (var token in path.Split(PropertyOfOp))
        {
            if (result == null)
            {
                return true;
            }

            var type = result.GetType();
            var property = PropertyCache.GetValue(type, static _ => new ConcurrentDictionary<string, PropertyInfo?>())
                .GetOrAdd(token, name => ResolveProperty(result.GetType(), name));

            if (property == null)
            {
                return false;
            }

            result = property.GetValue(result);
        }

        value = result;
        return true;
    }

    /// <summary>
    /// Escribe en una propiedad de la ruta. Devuelve false si no existe o es de solo lectura.
    /// </summary>
    [UnconditionalSuppressMessage("Trimming", "IL2075", Justification = "Reflection is required here.")]
    public static bool TrySetValueByPath(this object obj, string path, object? value)
    {
        if (string.IsNullOrWhiteSpace(path) || path == ".")
        {
            return false;
        }

        var lastDot = path.LastIndexOf('.');
        var target = obj;

        if (lastDot >= 0 && (!obj.TryGetValueByPath(path[..lastDot], out target) || target == null))
        {
            return false;
        }

        var property = ResolveProperty(target!.GetType(), path[(lastDot + 1)..]);

        if (property?.SetMethod?.IsPublic != true)
        {
            return false;
        }

        // Un tipo distinto (por ejemplo, 0 y 1 en un int) no se escribe: reflexión lanzaría una excepción.
        var type = Nullable.GetUnderlyingType(property.PropertyType) ?? property.PropertyType;

        if (value != null && !type.IsInstanceOfType(value))
        {
            return false;
        }

        property.SetValue(target, value);
        return true;
    }

    [UnconditionalSuppressMessage("Trimming", "IL2075", Justification = "Reflection is needed here.")]
    public static Type? GetPropertyTypeByPath([DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicProperties)] this Type type, string path)
    {
        if (type == null)
        {
            return null;
        }

        if (path == "." || string.IsNullOrWhiteSpace(path))
        {
            return type;
        }

        var resultType = type;

        foreach (var token in path.Split(PropertyOfOp))
        {
            var property = resultType.GetProperty(token, BindingFlags.Public | BindingFlags.Instance);

            if (property == null)
            {
                return null;
            }

            resultType = property.PropertyType;
        }

        return resultType;
    }

    [UnconditionalSuppressMessage("Trimming", "IL2075", Justification = "Reflection is required here.")]
    private static PropertyInfo? ResolveProperty([DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicProperties)] Type type, string name)
        => type.GetProperty(name, BindingFlags.Public | BindingFlags.Instance);
}
