using Civitas.Id.Sweden.Core;
using Civitas.Id.Sweden.Format;
using Civitas.Id.Sweden.Json.Converters;
using Civitas.Id.Sweden.Json.Tests.Converters;

namespace Civitas.Id.Sweden.Json.Tests;

public class CivitasIdSwedenJsonContextTests
{
    [Test]
    public async Task Context_KnowsEveryIdType()
    {
        var ctx = CivitasIdSwedenJsonContext.Default;
        await Assert.That(ctx.GetTypeInfo(typeof(PersonalId))).IsNotNull();
        await Assert.That(ctx.GetTypeInfo(typeof(CoordinationId))).IsNotNull();
        await Assert.That(ctx.GetTypeInfo(typeof(PhysicalPersonId))).IsNotNull();
        await Assert.That(ctx.GetTypeInfo(typeof(OrganisationId))).IsNotNull();
        await Assert.That(ctx.GetTypeInfo(typeof(SwedishOfficialId))).IsNotNull();
    }

    // Code compiled against 1.x looks this converter up in the Json assembly.
    [Test]
    public async Task OrganisationIdJsonConverter_IsForwardedToCore()
    {
        var forwarded = typeof(CivitasIdSwedenJsonContext).Assembly.GetForwardedTypes();

        await Assert.That(forwarded).Contains(typeof(OrganisationIdJsonConverter));
    }

    [Test]
    public async Task ChainedContext_WritesTheFormatOfTheConvertersInTheOptions()
    {
        const PnrFormat format = PnrFormat.LongFormatWithStandardSeparator;
        var opts = ConverterTesting.OptionsFromAdd(format, ConverterTesting.WrittenClock);
        opts.TypeInfoResolverChain.Add(CivitasIdSwedenJsonContext.Default);

        var id = PersonalId.Parse(OfficialNumbers.Centenarian.Long);

        await JsonFormats.AssertWrites(id, opts, id.Format(format)).ConfigureAwait(false);
        await JsonFormats.AssertRoundTrips(id, opts, opts).ConfigureAwait(false);
    }
}
