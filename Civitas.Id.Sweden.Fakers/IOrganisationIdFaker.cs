using Civitas.Id.Sweden.Core;
using Civitas.Id.Sweden.Format;
using JetBrains.Annotations;

namespace Civitas.Id.Sweden.Fakers;

/// <summary>
///     Faker contract for Swedish organisationsnummer.
/// </summary>
/// <remarks>
///     <para>
///         Non-generic because <see cref="OrganisationId" /> is a sealed concrete type
///         (no subtypes); a type parameter would be a single-valued degenerate.
///     </para>
///     <para>
///         <see cref="IIdFaker{T}.Generate()" /> gives an organisation number or, equally often, a sole trader's person
///         number. With a date it gives the number of a sole trader born on it, because other organisation numbers
///         have no date.
///     </para>
/// </remarks>
[PublicAPI]
public interface IOrganisationIdFaker : IIdFaker<OrganisationId>
{
    /// <summary>Generates an organisation number that starts with the digits of <paramref name="series" />.</summary>
    /// <param name="series">The series, whose digits are equally likely.</param>
    /// <returns>A number whose <see cref="OrganisationId.Series" /> is <paramref name="series" />.</returns>
    /// <exception cref="ArgumentOutOfRangeException">
    ///     <paramref name="series" /> is <see cref="OrganisationNumberSeries.Unknown" /> or not defined.
    /// </exception>
    OrganisationId Generate(OrganisationNumberSeries series);

    /// <summary>
    ///     Generates an organisation number that is not a personnummer or samordningsnummer. It starts with any digits
    ///     that the schema of Skatteverket's employer declaration allows: 10-39, 50-64, 66, 68 or 70-99, and then 2-9.
    /// </summary>
    /// <returns>
    ///     A number whose <see cref="OrganisationId.IsPersonNumber" /> is <see langword="false" />. That does not mean
    ///     that it is not personal data: see that property.
    /// </returns>
    OrganisationId GenerateOrganisationNumber();

    /// <summary>Generates the personnummer or samordningsnummer of a sole trader (enskild firma).</summary>
    /// <returns>A number whose <see cref="OrganisationId.IsPersonNumber" /> is <see langword="true" />.</returns>
    OrganisationId GeneratePersonNumber();
}
