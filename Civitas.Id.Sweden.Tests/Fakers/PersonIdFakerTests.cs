using Civitas.Id.Sweden.Core;
using Civitas.Id.Sweden.Errors;
using Civitas.Id.Sweden.Fakers;
using Civitas.Id.Sweden.Tests.Helpers;
using static Civitas.Id.Sweden.Tests.Fakers.PersonFakerSamples;

namespace Civitas.Id.Sweden.Tests.Fakers;

/// <summary>What both person fakers must do. The derived classes name the faker and its number.</summary>
/// <typeparam name="TId">The number the faker generates.</typeparam>
public abstract class PersonIdFakerTests<TId>
    where TId : PhysicalPersonId
{
    private const int Seed = 11;
    private const int Samples = 2000;
    private const int FewSamples = 50;
    private const int Defects = 11;
    private const int DateAndGenderCases = 8;

    /// <summary>At least this many of <see cref="FewSamples" /> * 2 random numbers differ.</summary>
    private const int MostlyDistinct = 90;

    /// <summary>The years a random birth date is drawn from.</summary>
    private const int FirstRandomYear = 1970;

    private const int YearAfterTheRandomOnes = 2020;
    private const int CentenarianAge = 100;
    private const int OldestCentenarianAge = 110;

    private protected abstract PersonFakerType<TId> Type { get; }

    [Test]
    public async Task Construction_EveryWay_GivesASwedishFaker()
    {
        PersonIdFaker<TId>[] fakers = [Type.Unseeded(), Type.Default, Type.WithSeed(Seed), Type.Seeded(Seed)];

        await Assert.That(fakers.IndexesWhere(faker => faker.CountryCode != "SE")).IsEmpty();
    }

    [Test]
    public async Task Construction_SameSeed_SameSequence()
    {
        var a = Type.Seeded(Seed);
        var b = Type.WithSeed(Seed);

        for (var i = 0; i < FewSamples; i++)
            await UnprintedAssert.AreEqual(a.Generate().LongFormat(), b.Generate().LongFormat()).ConfigureAwait(false);
    }

    [Test]
    public async Task Construction_NullRandom_Throws()
    {
        await Assert.That(() => Type.FromRandom(null!)).Throws<ArgumentNullException>();
    }

    [Test]
    public async Task Generate_Random_ParsesBackToItself()
    {
        var faker = Type.Seeded(Seed);
        var samples = Enumerable.Range(0, FewSamples).Select(_ => faker.Generate()).ToList();

        await Assert.That(samples.IndexesWhere(id => Type.Parse(id.LongFormat()) != id)).IsEmpty();
    }

    [Test]
    public async Task Generate_Random_BirthYearIsFrom1970To2019()
    {
        var faker = Type.Seeded(Seed);
        var years = Enumerable.Range(0, FewSamples * 2).Select(_ => faker.Generate().WholeBirthDate().Year).ToList();

        await Assert.That(years.IndexesWhere(year => year is < FirstRandomYear or >= YearAfterTheRandomOnes)).IsEmpty();
    }

    [Test]
    public async Task Generate_Random_NotPredominantlyOneNumber()
    {
        var faker = Type.Seeded(Seed);
        var distinct = Enumerable.Range(0, FewSamples * 2).Select(_ => faker.Generate().LongFormat()).Distinct();

        await Assert.That(distinct.Count()).IsGreaterThanOrEqualTo(MostlyDistinct);
    }

    [Test]
    public async Task GenerateMaleOrFemale_Random_HasThatGender()
    {
        var faker = Type.Seeded(Seed);
        var males = Enumerable.Range(0, FewSamples).Select(_ => faker.GenerateMale()).ToList();
        var females = Enumerable.Range(0, FewSamples).Select(_ => faker.GenerateFemale()).ToList();

        await Assert.That(males.IndexesWhere(id => !id.IsMale)).IsEmpty();
        await Assert.That(females.IndexesWhere(id => !id.IsFemale)).IsEmpty();
    }

    [Test]
    [Arguments(2000, 2, 29)]
    [Arguments(2024, 2, 29)]
    [Arguments(1920, 1, 1)]
    [Arguments(1975, 6, 15)]
    [Arguments(1985, 6, 15)]
    [Arguments(1985, 7, 15)]
    [Arguments(1990, 1, 1)]
    [Arguments(1990, 12, 31)]
    [Arguments(1995, 6, 15)]
    [Arguments(2005, 6, 15)]
    [Arguments(2015, 6, 15)]
    public async Task Generate_GivenDate_KeepsItAndParsesBack(int year, int month, int day)
    {
        var date = new DateOnly(year, month, day);
        var faker = Type.Seeded(Seed);
        var samples = Enumerable.Range(0, FewSamples).Select(_ => faker.Generate(date)).ToList();

        await Assert.That(samples.IndexesWhere(id => id.WholeBirthDate() != date)).IsEmpty();
        await Assert.That(samples.IndexesWhere(id => Type.Parse(id.LongFormat()) != id)).IsEmpty();
    }

    [Test]
    [Arguments(2000, 2, 29)]
    [Arguments(1985, 7, 15)]
    public async Task GenerateMaleOrFemale_GivenDate_KeepsItAndHasThatGender(int year, int month, int day)
    {
        var date = new DateOnly(year, month, day);
        var faker = Type.Seeded(Seed);
        var males = Enumerable.Range(0, FewSamples).Select(_ => faker.GenerateMale(date)).ToList();
        var females = Enumerable.Range(0, FewSamples).Select(_ => faker.GenerateFemale(date)).ToList();

        await Assert.That(males.IndexesWhere(id => !id.IsMale || id.WholeBirthDate() != date)).IsEmpty();
        await Assert.That(females.IndexesWhere(id => !id.IsFemale || id.WholeBirthDate() != date)).IsEmpty();
    }

    [Test]
    public async Task Generate_DateAsParts_IsTheDate()
    {
        var faker = Type.Seeded(Seed);
        var (year, month, day) = DateGivenAsParts;

        await Assert.That(faker.Generate(year, month, day).WholeBirthDate()).IsEqualTo(DateGivenAsParts);
        var male = faker.GenerateMale(year, month, day);
        var female = faker.GenerateFemale(year, month, day);

        await Assert.That(male.WholeBirthDate()).IsEqualTo(DateGivenAsParts);
        await Assert.That(male.IsMale).IsTrue();
        await Assert.That(female.WholeBirthDate()).IsEqualTo(DateGivenAsParts);
        await Assert.That(female.IsFemale).IsTrue();
    }

    [Test]
    [Arguments(2025, 13, 1)]
    [Arguments(2025, 2, 30)]
    public async Task Generate_PartsThatAreNoDate_Throw(int year, int month, int day)
    {
        var faker = Type.Seeded(Seed);

        await Assert.That(() => faker.Generate(year, month, day)).Throws<InvalidIdNumberException>();
        await Assert.That(() => faker.GenerateMale(year, month, day)).Throws<InvalidIdNumberException>();
        await Assert.That(() => faker.GenerateFemale(year, month, day)).Throws<InvalidIdNumberException>();
    }

    [Test]
    public async Task GenerateCentenarian_IsFrom100To110()
    {
        var faker = Type.Seeded(Seed);
        var ages = Enumerable.Range(0, FewSamples)
            .Select(_ => faker.GenerateCentenarian(CentenarianClock))
            .Select(id => id.TryGetAge(CentenarianClock, out var age) ? age : -1).ToList();

        await Assert.That(ages.IndexesWhere(age => age is < CentenarianAge or > OldestCentenarianAge)).IsEmpty();
    }

    /// <summary>The system clock cannot be pinned, but a centenarian is an adult on any date.</summary>
    [Test]
    public async Task GenerateCentenarian_WithoutClock_IsAnAdult()
    {
        var id = Type.Seeded(Seed).GenerateCentenarian();

        await Assert.That(id.TryIsAdult(out var adult) && adult).IsTrue();
    }

    [Test]
    public async Task Generate_Valid_ParsesToOwnType()
    {
        var faker = Type.Seeded(Seed);
        var samples = Enumerable.Range(0, Samples).Select(_ => faker.Generate(IdValidity.Valid)).ToList();

        await Assert.That(samples.Count(id => id is ValidGeneratedId)).IsEqualTo(Samples);
        await Assert.That(samples.IndexesWhere(id => Type.Parse(id.Text).LongFormat() != id.Text)).IsEmpty();
        await Assert.That(samples.IndexesWhere(id => !IndependentLuhn.IsValid(id.Text))).IsEmpty();
    }

    [Test]
    public async Task Generate_Valid_KeepsBirthDateAndGender()
    {
        var faker = Type.Seeded(Seed);
        var cases = Dates.SelectMany(_ => Genders, (date, gender) => (date, gender)).ToList();

        await Assert.That(cases.Count).IsEqualTo(DateAndGenderCases);
        foreach (var (date, gender) in cases)
        {
            var id = Type.Parse(faker.Generate(IdValidity.Valid, date, gender).Text);
            await Assert.That(id.WholeBirthDate()).IsEqualTo(date);
            await Assert.That(id.IsMale).IsEqualTo(gender == IdGender.Male);
        }
    }

    [Test]
    public async Task Generate_Valid_KeepsBirthDateAlone()
    {
        var faker = Type.Seeded(Seed);
        foreach (var date in Dates)
        {
            var samples = Enumerable.Range(0, Samples)
                .Select(_ => Type.Parse(faker.Generate(IdValidity.Valid, date).Text)).ToList();

            await Assert.That(samples.Count(id => id.WholeBirthDate() == date)).IsEqualTo(Samples);
            await Assert.That(samples.Select(id => id.IsMale).Distinct().Count()).IsEqualTo(Genders.Length);
        }
    }

    [Test]
    public async Task Generate_Valid_KeepsGenderAlone()
    {
        var faker = Type.Seeded(Seed);
        foreach (var gender in Genders)
        {
            var samples = Enumerable.Range(0, Samples)
                .Select(_ => Type.Parse(faker.Generate(IdValidity.Valid, null, gender).Text)).ToList();

            await Assert.That(samples.Count(id => id.IsMale == (gender == IdGender.Male))).IsEqualTo(Samples);
            await Assert.That(samples.Select(id => id.WholeBirthDate()).Distinct().Count()).IsGreaterThan(1);
        }
    }

    [Test]
    public async Task Generate_SameSeed_SameText()
    {
        foreach (var validity in Enum.GetValues<IdValidity>())
            await Assert.That(Type.Seeded(Seed).Generate(validity)).IsEqualTo(Type.Seeded(Seed).Generate(validity));
    }

    [Test]
    public async Task Generate_Invalid_IsRejectedByEveryParserAndYieldsEverySupportedDefect()
    {
        var faker = Type.Seeded(Seed);
        var samples = Enumerable.Range(0, Samples)
            .Select(_ => faker.Generate(IdValidity.Invalid)).OfType<InvalidGeneratedId>().ToList();

        await Assert.That(samples.Count).IsEqualTo(Samples);
        await Assert.That(samples.IndexesWhere(id => ParserProbe.AcceptedBy(id.Text).Count > 0)).IsEmpty();
        await Assert.That(samples.Select(id => id.Defect).Distinct()).IsEquivalentTo(faker.SupportedDefects);
        await Assert.That(faker.SupportedDefects.Count).IsEqualTo(Defects);
    }

    [Test]
    public async Task Generate_InvalidForLeapYear_NeverSelectsNonLeapFebruary29()
    {
        var faker = Type.Seeded(Seed);
        var selected = Enumerable.Range(0, Samples)
            .Select(_ => faker.Generate(IdValidity.Invalid, LeapDay)).OfType<InvalidGeneratedId>()
            .Select(id => id.Defect).Distinct().ToList();

        await Assert.That(selected.Count).IsEqualTo(Defects - 1);
        await Assert.That(selected).DoesNotContain(IdDefect.NonLeapFebruary29);
    }

    /// <summary>The same seed gives the valid number that the defect was made from.</summary>
    [Test]
    public async Task Generate_Defect_ReturnsThatDefectAndBreaksOnlyThatRule()
    {
        IReadOnlyList<DateOnly?> dates = [null, CenturyWithoutLeapDay];
        IReadOnlyList<IdGender?> genders = [null, IdGender.Male, IdGender.Female];
        var samples = Type.Seeded(Seed).SupportedDefects.SelectMany(defect => Enumerable.Range(0, Samples).Select(
            seed =>
            {
                var date = dates[seed % dates.Count];
                var gender = genders[seed % genders.Count];
                return (Defect: defect,
                    Id: Type.Seeded(seed).Generate(defect, date, gender),
                    Valid: Type.Seeded(seed).Generate(IdValidity.Valid, date, gender).Text);
            })).ToList();

        await Assert.That(samples.Count).IsEqualTo(Samples * Defects);
        await Assert.That(samples.IndexesWhere(s => s.Id.Defect != s.Defect)).IsEmpty();
        await Assert.That(samples.IndexesWhere(s => !DefectInspection.BreaksOnlyItsRule(s.Id, s.Valid))).IsEmpty();
        await Assert.That(samples.IndexesWhere(s => ParserProbe.AcceptedBy(s.Id.Text).Count > 0)).IsEmpty();
    }

    [Test]
    public async Task Generate_NonLeapFebruary29ForLeapYear_Throws()
    {
        await Assert.That(() => Type.Seeded(Seed).Generate(IdDefect.NonLeapFebruary29, LeapDay))
            .ThrowsExactly<ArgumentException>();
    }

    /// <summary>Two dates are leap days, which the defect of another rule would be refused for.</summary>
    [Test]
    public async Task Generate_BirthDateOutsideTheLimits_ThrowsWithoutADraw()
    {
        IReadOnlyList<DateOnly> outside =
        [
            DateOnly.MinValue, new(BirthYearCases.FirstAcceptedYear - 1, 12, 31), new(1796, 2, 29),
            new(BirthYearCases.LastAcceptedYear + 1, 1, 1), new(2104, 2, 29), DateOnly.MaxValue
        ];
        var calls = Enum.GetValues<IdValidity>()
            .Select(validity =>
                (Action<PersonIdFaker<TId>, DateOnly>)((faker, date) => faker.Generate(validity, date)))
            .Concat(Enum.GetValues<IdDefect>().Select(defect =>
                (Action<PersonIdFaker<TId>, DateOnly>)((faker, date) => faker.Generate(defect, date))))
            .ToList();

        foreach (var (call, date) in calls.SelectMany(_ => outside, (call, date) => (call, date)))
        {
            var faker = Type.Seeded(Seed);

            var thrown = await Assert.That(() => call(faker, date)).ThrowsExactly<ArgumentOutOfRangeException>();
            await Assert.That(thrown!.ParamName).IsEqualTo("birthDate");
            await Assert.That(faker.Generate(IdValidity.Valid)).IsEqualTo(Type.Seeded(Seed).Generate(IdValidity.Valid));
        }
    }

    [Test]
    public async Task Generate_UndefinedArgument_Throws()
    {
        var faker = Type.Seeded(Seed);

        await Assert.That(() => faker.Generate((IdValidity)(-1))).Throws<ArgumentOutOfRangeException>();
        await Assert.That(() => faker.Generate((IdDefect)(-1))).Throws<ArgumentOutOfRangeException>();
        await Assert.That(() => faker.Generate(IdValidity.Valid, null, (IdGender)(-1)))
            .Throws<ArgumentOutOfRangeException>();
        await Assert.That(() => faker.Generate(IdDefect.TooLong, null, (IdGender)(-1)))
            .Throws<ArgumentOutOfRangeException>();
    }
}
