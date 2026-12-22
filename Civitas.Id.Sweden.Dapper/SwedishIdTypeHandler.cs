using System.Data;
using Civitas.Id.Sweden.Core;
using Dapper;
using JetBrains.Annotations;

namespace Civitas.Id.Sweden.Dapper;

/// <summary>
///     The common base of the Dapper type handlers of the ID types: writes a <typeparamref name="TId" /> as
///     <see cref="SwedishOfficialId.ToRoundTripString" /> to an <see cref="DbType.AnsiString" /> parameter of size 12,
///     and reads it back with the handler's parse function. Its constructor is private protected, so code outside this
///     library and its friend assemblies cannot derive from it.
/// </summary>
/// <remarks>
///     <para>
///         Setting <see cref="DbType" /> and <see cref="IDbDataParameter.Size" /> prevents the SQL Server
///         <c>nvarchar</c> implicit conversion that defeats index seeks: Dapper does not override them after a handler
///         for custom types, only for <see cref="string" /> properties (Dapper issue #2141).
///     </para>
///     <para>
///         The parameter is typed for SQL NULL too. Dapper hands a null ID to a handler as <see cref="DBNull" />, which
///         <see cref="SqlMapper.TypeHandler{T}" /> writes to the parameter without typing it, so this class implements
///         <see cref="SqlMapper.ITypeHandler" /> itself and sends <see cref="DBNull" /> through
///         <see cref="SetValue(IDbDataParameter, TId)" />.
///     </para>
///     <para>
///         Stateless and thread-safe: register each handler's <c>Default</c> instance via
///         <see cref="CivitasIdSwedenDapperSetup.Register" />.
///     </para>
/// </remarks>
/// <typeparam name="TId">The ID type handled.</typeparam>
[PublicAPI]
public abstract class SwedishIdTypeHandler<TId> : SqlMapper.TypeHandler<TId>, SqlMapper.ITypeHandler
    where TId : SwedishOfficialId
{
    /// <summary>
    ///     The widest text written: a person's number in its long form, and a sole trader's organisation number, which
    ///     is the bearer's, are 12 digits; a legal person's organisation number is 10.
    /// </summary>
    internal const int StoredLength = 12;

    private readonly Func<string, TId> _parse;

    private protected SwedishIdTypeHandler(Func<string, TId> parse) => _parse = parse;

    /// <summary>
    ///     Writes <paramref name="value" /> to <paramref name="parameter" /> as <see cref="DbType.AnsiString" /> of
    ///     size 12, and <see langword="null" /> as <see cref="DBNull.Value" />.
    /// </summary>
    /// <param name="parameter">The Dapper-supplied parameter.</param>
    /// <param name="value">The value to write, or <see langword="null" /> for SQL NULL.</param>
    /// <exception cref="ArgumentNullException">
    ///     Thrown when <paramref name="parameter" /> is <see langword="null" />.
    /// </exception>
    public sealed override void SetValue(IDbDataParameter parameter, TId? value)
    {
        ArgumentNullException.ThrowIfNull(parameter);
        // Typed even for NULL: an untyped NULL risks sql_variant and plan instability against indexed varchar(12).
        parameter.DbType = DbType.AnsiString;
        parameter.Size = StoredLength;
        parameter.Value = value is null ? DBNull.Value : value.ToRoundTripString();
    }

    /// <summary>Reads a column value as a <typeparamref name="TId" />.</summary>
    /// <remarks>Dapper returns <see langword="null" /> for <see cref="DBNull" /> before calling this method.</remarks>
    /// <param name="value">The provider-supplied column value; expected to be a <see cref="string" />.</param>
    /// <returns>The parsed ID.</returns>
    /// <exception cref="ArgumentNullException">
    ///     Thrown when <paramref name="value" /> is <see langword="null" />.
    /// </exception>
    /// <exception cref="DataException">
    ///     Thrown when <paramref name="value" /> is not a <see cref="string" />; the message names its type.
    /// </exception>
    /// <exception cref="Errors.InvalidIdNumberException">
    ///     Thrown when <paramref name="value" /> is not a valid <typeparamref name="TId" />.
    /// </exception>
    public sealed override TId Parse(object value)
    {
        ArgumentNullException.ThrowIfNull(value);
        return value is string text
            ? _parse(text)
            : throw new DataException($"Cannot convert {value.GetType().FullName} to {typeof(TId).Name}.");
    }

    /// <inheritdoc />
    void SqlMapper.ITypeHandler.SetValue(IDbDataParameter parameter, object value) =>
        SetValue(parameter, value is DBNull ? null : (TId)value);
}
