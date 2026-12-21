using System.ComponentModel;
using System.Globalization;
using Civitas.Id.Sweden.Core;
using JetBrains.Annotations;

namespace Civitas.Id.Sweden.TypeConverters;

/// <summary>
///     The common base of the converters of the ID types: converts a <typeparamref name="TId" /> to and from a
///     <see cref="string" />, and leaves every other conversion to <see cref="TypeConverter" />. Writes
///     <see cref="SwedishOfficialId.ToRoundTripString" />, which the converter reads back as an equal ID, except that
///     <see cref="SwedishOfficialIdTypeConverter" /> reads a sole trader's <see cref="OrganisationId" /> back as the
///     bearer's <see cref="PhysicalPersonId" />. Its constructor is private protected, so code outside this library
///     and its friend assemblies cannot derive from it.
/// </summary>
/// <typeparam name="TId">The ID type converted.</typeparam>
[PublicAPI]
public abstract class SwedishIdTypeConverter<TId> : TypeConverter
    where TId : SwedishOfficialId
{
    private readonly Func<string, TId> _parse;

    private protected SwedishIdTypeConverter(Func<string, TId> parse) => _parse = parse;

    /// <inheritdoc />
    public override bool CanConvertFrom(ITypeDescriptorContext? context, Type sourceType)
        => sourceType == typeof(string) || base.CanConvertFrom(context, sourceType);

    /// <inheritdoc />
    public override bool CanConvertTo(ITypeDescriptorContext? context, Type? destinationType)
        => destinationType == typeof(string) || base.CanConvertTo(context, destinationType);

    /// <inheritdoc />
    public override object? ConvertFrom(ITypeDescriptorContext? context, CultureInfo? culture, object value)
        => value is string s ? _parse(s) : base.ConvertFrom(context, culture, value);

    /// <inheritdoc />
    public override object? ConvertTo(
        ITypeDescriptorContext? context, CultureInfo? culture, object? value, Type destinationType)
        => destinationType == typeof(string) && value is TId id
            ? id.ToRoundTripString()
            : base.ConvertTo(context, culture, value, destinationType);
}
