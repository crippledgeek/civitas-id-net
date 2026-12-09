using System.ComponentModel;
using System.Globalization;
using Civitas.Id.Sweden.Core;
using JetBrains.Annotations;

namespace Civitas.Id.Sweden.TypeConverters;

/// <summary>
///     Converts <see cref="OrganisationId" /> values to and from their canonical
///     string form for use with <see cref="TypeDescriptor" />-driven scenarios
///     (IConfiguration, designer host, third-party serializers).
/// </summary>
/// <remarks>
///     Writes <see cref="OrganisationId.ToRoundTripString" />: the 10-digit number for a legal person and
///     the bearer's 12-digit number for a sole trader (Enskild firma), whose 10-digit form drops the century
///     and cannot be read back.
/// </remarks>
[PublicAPI]
public sealed class OrganisationIdTypeConverter : TypeConverter
{
    /// <inheritdoc />
    public override bool CanConvertFrom(ITypeDescriptorContext? context, Type sourceType)
        => sourceType == typeof(string) || base.CanConvertFrom(context, sourceType);

    /// <inheritdoc />
    public override bool CanConvertTo(ITypeDescriptorContext? context, Type? destinationType)
        => destinationType == typeof(string) || base.CanConvertTo(context, destinationType);

    /// <inheritdoc />
    public override object? ConvertFrom(ITypeDescriptorContext? context, CultureInfo? culture, object value)
        => value switch
        {
            string s when OrganisationId.TryParse(s, out var id) => id,
            string s => OrganisationId.Parse(s), // throws — reached only when TryParse already returned false
            _ => base.ConvertFrom(context, culture, value)
        };

    /// <inheritdoc />
    public override object? ConvertTo(
        ITypeDescriptorContext? context, CultureInfo? culture,
        object? value, Type destinationType)
        => destinationType == typeof(string) && value is OrganisationId id
            ? id.ToRoundTripString()
            : base.ConvertTo(context, culture, value, destinationType);
}
