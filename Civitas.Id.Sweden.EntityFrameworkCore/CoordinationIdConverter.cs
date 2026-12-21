using Civitas.Id.Sweden.Core;
using JetBrains.Annotations;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace Civitas.Id.Sweden.EntityFrameworkCore;

/// <summary>
///     EF Core <see cref="ValueConverter{TModel,TProvider}"/> mapping
///     <see cref="CoordinationId"/> to its canonical 12-digit string form.
/// </summary>
/// <remarks>
///     Storage shape: <c>varchar(12)</c> on SQL Server / Postgres / MySQL,
///     <c>TEXT</c> on SQLite. Writes <see cref="SwedishOfficialId.ToRoundTripString"/>, which for a person is
///     <see cref="SwedishOfficialId.LongFormat"/>; reads with <see cref="CoordinationId.Parse(string)"/>.
/// </remarks>
[PublicAPI]
public sealed class CoordinationIdConverter() : SwedishIdValueConverter<CoordinationId>(s => CoordinationId.Parse(s));
