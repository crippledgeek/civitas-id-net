using System.Diagnostics;
using Civitas.Id.Sweden.Format;
using Civitas.Id.Sweden.Json.Extensions;
using Civitas.Id.Sweden.Json.Options;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Options;

namespace Civitas.Id.Sweden.Json.Tests.Extensions;

public class CivitasIdSwedenJsonServiceCollectionExtensionsTests
{
    public class NoArgOverload
    {
        [Test]
        public async Task RegistersDefaults()
        {
            var sp = new ServiceCollection()
                .AddCivitasIdSwedenJson()
                .BuildServiceProvider();
            var opts = sp.GetRequiredService<IOptions<CivitasIdSwedenJsonOptions>>().Value;
            await Assert.That(opts.PersonnummerFormat).IsEqualTo(PnrFormat.LongFormat);
        }
    }

    public class ActionOverload
    {
        [Test]
        public async Task NullServices_Throws()
        {
            await Assert.That(() =>
                    ((IServiceCollection)null!).AddCivitasIdSwedenJson(_ => { }))
                .Throws<ArgumentNullException>();
        }

        [Test]
        public async Task NullConfigure_Throws()
        {
            await Assert.That(() =>
                    new ServiceCollection().AddCivitasIdSwedenJson((Action<CivitasIdSwedenJsonOptions>)null!))
                .Throws<ArgumentNullException>();
        }
    }

    public class OptionsValidation
    {
        [Test]
        [MethodDataSource(typeof(JsonFormats), nameof(JsonFormats.AcceptedThroughEachOverload))]
        public async Task Accepts_Format(RegistrationOverload overload, PnrFormat format)
        {
            var opts = Resolve(overload, format);
            await Assert.That(opts.PersonnummerFormat).IsEqualTo(format);
        }

        [Test]
        [MethodDataSource(typeof(JsonFormats), nameof(JsonFormats.RejectedThroughEachOverload))]
        public async Task Rejects_Format(RegistrationOverload overload, PnrFormat format)
        {
            var exception = await Assert
                .That(() => Resolve(overload, format))
                .Throws<OptionsValidationException>();
            await Assert.That(exception!.Failures).IsEquivalentTo([FailureFor(format)]);
        }

        [Test]
        public async Task MultipleCalls_ReportTheFailureOnce()
        {
            const PnrFormat format = PnrFormat.ShortFormat;
            var services = new ServiceCollection();
            services.AddCivitasIdSwedenJson(static o => o.PersonnummerFormat = format);
            services.AddCivitasIdSwedenJson();

            var exception = await Assert
                .That(() => services.BuildServiceProvider()
                    .GetRequiredService<IOptions<CivitasIdSwedenJsonOptions>>().Value)
                .Throws<OptionsValidationException>();
            await Assert.That(exception!.Failures).HasSingleItem();
        }

        // The generated binder skips an empty value, where the reflection binder threw.
        [Test]
        public async Task EmptyPersonnummerFormatInConfiguration_KeepsDefault()
        {
            var configuration = new ConfigurationBuilder()
                .AddInMemoryCollection(new Dictionary<string, string?>
                {
                    [nameof(CivitasIdSwedenJsonOptions.PersonnummerFormat)] = ""
                })
                .Build();
            var opts = new ServiceCollection().AddCivitasIdSwedenJson(configuration).BuildServiceProvider()
                .GetRequiredService<IOptions<CivitasIdSwedenJsonOptions>>().Value;
            await Assert.That(opts.PersonnummerFormat).IsEqualTo(PnrFormat.LongFormat);
        }

        // Starting a host validates the options without anything resolving them, so a rejected format stops the app.
        [Test]
        [MatrixDataSource]
        public async Task HostStart_RejectsFormat([Matrix] RegistrationOverload overload)
        {
            const PnrFormat format = PnrFormat.ShortFormat;
            await HostStart.AssertFailsValidation(services => Register(services, overload, format), FailureFor(format))
                .ConfigureAwait(false);
        }

        private static string FailureFor(PnrFormat format) =>
            JsonFormats.FailureFor(nameof(CivitasIdSwedenJsonOptions.PersonnummerFormat), format);

        // Resolves the options registered through one overload; resolving runs every validation rule.
        private static CivitasIdSwedenJsonOptions Resolve(RegistrationOverload overload, PnrFormat format)
        {
            var services = new ServiceCollection();
            Register(services, overload, format);
            return services.BuildServiceProvider()
                .GetRequiredService<IOptions<CivitasIdSwedenJsonOptions>>().Value;
        }

        // Registers format through one overload. Configuration binds the format's string form: its name, or its number
        // when it has none.
        private static void Register(IServiceCollection services, RegistrationOverload overload, PnrFormat format)
        {
            _ = overload switch
            {
                RegistrationOverload.Action => services.AddCivitasIdSwedenJson(o => o.PersonnummerFormat = format),
                RegistrationOverload.Configuration => services.AddCivitasIdSwedenJson(
                    new ConfigurationBuilder()
                        .AddInMemoryCollection(new Dictionary<string, string?>
                        {
                            [nameof(CivitasIdSwedenJsonOptions.PersonnummerFormat)] = format.ToString()
                        })
                        .Build()),
                _ => throw new UnreachableException($"Unknown overload {overload}.")
            };
        }
    }
}
