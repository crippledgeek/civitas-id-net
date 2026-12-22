using Civitas.Id.Sweden.Core;
using Civitas.Id.Sweden.Tests.Helpers;

namespace Civitas.Id.Sweden.Tests.Core;

/// <summary>
///     Tests for cross-conversion methods between PersonalId / CoordinationId / OrganisationId.
/// </summary>
public class CrossConversionTests
{
    // Modern numbers so round-trip via 10-digit ShortFormat preserves century inference
    // (today >= 2026, sliding window resolves "00" → 2000, "00" coord → 2000).
    private static readonly string ValidPersonalId = OfficialNumbers.Modern.Long;
    private static readonly string ValidCoordinationId = OfficialNumbers.ModernSamordningsnummer.Long;
    private static readonly string ValidOrganisationId = LegalPersonNumbers.Aktiebolag.Digits; // an aktiebolag

    public class PersonalToOrganisation
    {
        [Test]
        public async Task ToOrganisationId_HasAPersonNumber()
        {
            var person = PersonalId.Parse(ValidPersonalId);
            var org = person.ToOrganisationId();
            await Assert.That(org.IsPersonNumber).IsTrue();
        }

        [Test]
        public async Task ToOrganisationId_ShortFormatMatches()
        {
            var person = PersonalId.Parse(ValidPersonalId);
            var org = person.ToOrganisationId();
            await Assert.That(org.ShortFormat()).IsEqualTo(person.ShortFormat());
        }
    }

    public class CoordinationToOrganisation
    {
        [Test]
        public async Task ToOrganisationId_HasAPersonNumber()
        {
            var coord = CoordinationId.Parse(ValidCoordinationId);
            var org = coord.ToOrganisationId();
            await Assert.That(org.IsPersonNumber).IsTrue();
        }

        [Test]
        public async Task ToOrganisationId_ShortFormatMatches()
        {
            var coord = CoordinationId.Parse(ValidCoordinationId);
            var org = coord.ToOrganisationId();
            await Assert.That(org.ShortFormat()).IsEqualTo(coord.ShortFormat());
        }
    }

    public class PhysicalPersonToOrganisation
    {
        [Test]
        public async Task ToOrganisationId_OnTheBaseType_RoundTripsEitherKind()
        {
            PhysicalPersonId[] people = [PersonalId.Parse(ValidPersonalId), CoordinationId.Parse(ValidCoordinationId)];

            var back = people.Select(person => person.ToOrganisationId().ToPhysicalPersonId());

            await Assert.That(back.SequenceEqual(people)).IsTrue();
        }

        [Test]
        public async Task ToPhysicalPersonId_KeepsTheKind_AtTheDayDigitBoundaries()
        {
            // December, which has a 31st.
            var december = GeneratedNumbers.TwentiethCentury;
            PhysicalPersonId[] people =
            [
                GeneratedNumbers.Person(new DateOnly(december.Year, december.Month, 31)), // day digits 31
                GeneratedNumbers.CoordinationPerson(PartialBirthDate.OfYearMonth(december.Year, december.Month)), // 60
                GeneratedNumbers.CoordinationPerson(new DateOnly(december.Year, december.Month, 1)) // 61
            ];

            var back = people.Select(person => person.ToOrganisationId().ToPhysicalPersonId());

            await Assert.That(back.SequenceEqual(people)).IsTrue();
        }
    }

    public class OrganisationToPersonOfficial
    {
        [Test]
        public async Task FromPersonalIdRoundtrip_ReturnsEqualPersonalId()
        {
            var original = PersonalId.Parse(ValidPersonalId);
            var asOrg = original.ToOrganisationId();
            var back = asOrg.ToPhysicalPersonId();
            await Assert.That(back).IsEqualTo(original);
        }

        [Test]
        public async Task FromCoordinationRoundtrip_ReturnsEqualCoordination()
        {
            var original = CoordinationId.Parse(ValidCoordinationId);
            var asOrg = original.ToOrganisationId();
            var back = asOrg.ToPhysicalPersonId();
            await Assert.That(back).IsEqualTo(original);
        }

        [Test]
        public async Task LegalPerson_ReturnsNull()
        {
            // A legal-person orgnummer, not derived from any person ID.
            var org = OrganisationId.Parse(ValidOrganisationId);
            var asPerson = org.ToPhysicalPersonId();
            await Assert.That(asPerson).IsNull();
        }
    }
}
