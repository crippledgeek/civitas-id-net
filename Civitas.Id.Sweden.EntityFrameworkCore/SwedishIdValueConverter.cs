using System.Linq.Expressions;
using Civitas.Id.Sweden.Core;
using JetBrains.Annotations;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace Civitas.Id.Sweden.EntityFrameworkCore;

/// <summary>
///     The common base of the EF Core converters of the ID types: writes a <typeparamref name="TId" /> as
///     <see cref="SwedishOfficialId.ToRoundTripString" />, reads it back with the converter's parse function, and
///     declares mapping hints for a non-Unicode column of 12 characters. Its constructor is
///     private protected, so code outside this library and its friend assemblies cannot derive from it.
/// </summary>
/// <remarks>
///     Stateless and thread-safe: EF Core reuses a single instance across
///     <see cref="Microsoft.EntityFrameworkCore.DbContext" /> instances.
/// </remarks>
/// <typeparam name="TId">The ID type stored.</typeparam>
[PublicAPI]
public abstract class SwedishIdValueConverter<TId> : ValueConverter<TId, string>
    where TId : SwedishOfficialId
{
    /// <summary>
    ///     The widest text stored: a person's number in its long form, and a sole trader's organisation number, which
    ///     is the bearer's, are 12 digits; a legal person's organisation number is 10.
    /// </summary>
    internal const int StoredLength = 12;

    /// <summary>The stored text is digits only, so the column need not be Unicode.</summary>
    internal const bool StoredAsUnicode = false;

    private protected SwedishIdValueConverter(Expression<Func<string, TId>> parse)
        : base(
            id => id.ToRoundTripString(),
            parse,
            new ConverterMappingHints(size: StoredLength, unicode: StoredAsUnicode))
    {
    }
}
