using System.Diagnostics;
using System.Text.Json;
using Civitas.Id.Sweden.Core;
using Civitas.Id.Sweden.Format;
using Microsoft.Extensions.Options;
using HttpJsonOptions = Microsoft.AspNetCore.Http.Json.JsonOptions;
using MvcJsonOptions = Microsoft.AspNetCore.Mvc.JsonOptions;

namespace Civitas.Id.Sweden.AspNetCore.Tests.Json;

public sealed class FormatAwareConverterTests
{
    /// <summary>Which ASP.NET Core JSON options a test serializes with: public, because test methods take it.</summary>
    public enum JsonSurface
    {
        /// <summary><c>Microsoft.AspNetCore.Http.Json.JsonOptions</c>, read by minimal APIs.</summary>
        Http,

        /// <summary><c>Microsoft.AspNetCore.Mvc.JsonOptions</c>, read by MVC controllers.</summary>
        Mvc
    }

    /// <summary>
    ///     The registered clock, which pins the expected output to one year. It does not tell the registered clock from
    ///     the real one: the bearers written here get the same separator under both.
    ///     <c>RegisteredTimeProvider_DecidesTheSeparatorYear</c> pins the pass-through.
    /// </summary>
    private static readonly TimeProvider Clock = MidYear.ClockIn(2026);

    private static readonly Func<IServiceProvider, JsonSerializerOptions> HttpSerializer = static sp =>
        sp.GetRequiredService<IOptions<HttpJsonOptions>>().Value.SerializerOptions;

    private static readonly Func<IServiceProvider, JsonSerializerOptions> MvcSerializer = static sp =>
        sp.GetRequiredService<IOptions<MvcJsonOptions>>().Value.JsonSerializerOptions;

    [Test]
    [MethodDataSource(typeof(JsonFormats), nameof(JsonFormats.AcceptedThroughEachOverload))]
    public async Task HttpJsonOptions_WriteTheConfiguredFormat(RegistrationOverload overload, PnrFormat format)
    {
        await AssertWritesTheConfiguredFormat(overload, format, SerializerOf(JsonSurface.Http)).ConfigureAwait(false);
    }

    [Test]
    [MethodDataSource(typeof(JsonFormats), nameof(JsonFormats.AcceptedThroughEachOverload))]
    public async Task MvcJsonOptions_WriteTheConfiguredFormat(RegistrationOverload overload, PnrFormat format)
    {
        await AssertWritesTheConfiguredFormat(overload, format, SerializerOf(JsonSurface.Mvc)).ConfigureAwait(false);
    }

    [Test]
    [MatrixDataSource]
    public async Task RegisteredTimeProvider_DecidesTheSeparatorYear(
        [Matrix] RegistrationOverload overload, [Matrix] JsonSurface surface)
    {
        const PnrFormat format = PnrFormat.ShortFormatWithSeparator;
        var bearer = PersonalId.Parse(OfficialNumbers.HundredIn1995.Long);
        var yearBefore = CentenaryYears.Before(bearer);
        var yearTurning100 = CentenaryYears.Turning100(bearer);

        var beforeProvider = Provider(overload, format, MidYear.ClockIn(yearBefore));
        await using var beforeProviderDisposal = beforeProvider.ConfigureAwait(false);
        var afterProvider = Provider(overload, format, MidYear.ClockIn(yearTurning100));
        await using var afterProviderDisposal = afterProvider.ConfigureAwait(false);
        var serializerOf = SerializerOf(surface);
        var writtenBefore = JsonFormats.Written(bearer, serializerOf(beforeProvider));
        var writtenAfter = JsonFormats.Written(bearer, serializerOf(afterProvider));

        await Assert.That(string.Equals(writtenBefore, writtenAfter, StringComparison.Ordinal)).IsFalse();
        await UnprintedAssert.AreEqual(writtenBefore, bearer.Format(format, MidYear.DateIn(yearBefore)))
            .ConfigureAwait(false);
        await UnprintedAssert.AreEqual(writtenAfter, bearer.Format(format, MidYear.DateIn(yearTurning100)))
            .ConfigureAwait(false);
    }

    [Test]
    [MatrixDataSource]
    public async Task NoTimeProvider_UsesTheSystemClock([Matrix] RegistrationOverload overload)
    {
        // Pins that the setups resolve, and write against the system clock, with no TimeProvider registered. A long
        // format for a modern bearer reads the same in every year, so the year boundary cannot flake it.
        const PnrFormat format = PnrFormat.LongFormatWithSeparator;
        var bearer = PersonalId.Parse(OfficialNumbers.Modern.Long);

        var provider = Provider(overload, format, null);
        await using var providerDisposal = provider.ConfigureAwait(false);

        await JsonFormats.AssertWrites(bearer, HttpSerializer(provider), bearer.Format(format)).ConfigureAwait(false);
    }

    private static Func<IServiceProvider, JsonSerializerOptions> SerializerOf(JsonSurface surface) => surface switch
    {
        JsonSurface.Http => HttpSerializer,
        JsonSurface.Mvc => MvcSerializer,
        _ => throw new UnreachableException($"Unknown surface {surface}.")
    };

    // Writes a centenarian personnummer and samordningsnummer, whose inferred separator is "+", a modern personnummer,
    // whose is "-", and a sole trader, whose round-trip string the format does not touch, and reads each back.
    private static async Task AssertWritesTheConfiguredFormat(
        RegistrationOverload overload, PnrFormat format, Func<IServiceProvider, JsonSerializerOptions> serializerOf)
    {
        var provider = Provider(overload, format, Clock);
        await using var providerDisposal = provider.ConfigureAwait(false);
        var options = serializerOf(provider);
        var personnummer = PersonalId.Parse(OfficialNumbers.Centenarian.Long);
        var modern = PersonalId.Parse(OfficialNumbers.Modern.Long);
        var samordningsnummer = CoordinationId.Parse(OfficialNumbers.CentenarianSamordningsnummer.Long);
        var soleTrader = OrganisationId.Parse(SoleTraders.Number(SoleTrader.CentenarianPersonnummer).Long);

        await AssertWritesAndReadsBack(personnummer, options, personnummer.Format(format, Clock)).ConfigureAwait(false);
        await AssertWritesAndReadsBack(modern, options, modern.Format(format, Clock)).ConfigureAwait(false);
        await AssertWritesAndReadsBack(samordningsnummer, options, samordningsnummer.Format(format, Clock)).ConfigureAwait(false);
        await AssertWritesAndReadsBack(soleTrader, options, soleTrader.ToRoundTripString()).ConfigureAwait(false);
    }

    private static async Task AssertWritesAndReadsBack<T>(T id, JsonSerializerOptions options, string expected)
    {
        await JsonFormats.AssertWrites(id, options, expected).ConfigureAwait(false);
        await JsonFormats.AssertRoundTrips(id, options, options).ConfigureAwait(false);
    }

    /// <summary>
    ///     The services <c>AddCivitasIdSwedenAspNetCore</c> registers through <paramref name="overload" /> for
    ///     <paramref name="format" />, with <paramref name="clock" /> registered as the <see cref="TimeProvider" /> when
    ///     it is not null.
    /// </summary>
    private static ServiceProvider Provider(RegistrationOverload overload, PnrFormat format, TimeProvider? clock)
    {
        var services = new ServiceCollection();
        if (clock is not null)
            services.AddSingleton(clock);
        AspNetCoreRegistration.Register(services, overload, format);
        return services.BuildServiceProvider();
    }
}
