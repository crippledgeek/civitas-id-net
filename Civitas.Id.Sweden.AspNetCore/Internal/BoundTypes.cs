using Civitas.Id.Sweden.Core;

namespace Civitas.Id.Sweden.AspNetCore.Internal;

/// <summary>What the binding and OpenAPI setups ask about a type, answered once for both.</summary>
internal static class BoundTypes
{
    /// <summary>The type itself, or the value type that a nullable one wraps.</summary>
    public static Type WithoutNullable(Type type) => Nullable.GetUnderlyingType(type) ?? type;

    /// <summary>Whether <paramref name="type"/> is <see cref="PartialBirthDate"/> or a nullable one.</summary>
    public static bool IsPartialBirthDate(Type type) => WithoutNullable(type) == typeof(PartialBirthDate);
}
