using System.Diagnostics;
using Civitas.Id.Sweden.Format;
using Civitas.Id.Sweden.Json.Converters;
using Civitas.Id.Sweden.Json.Extensions;
using Civitas.Id.Sweden.Json.Options;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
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
            await Assert.That(exception!.Message).Contains("PersonnummerFormat ");
            await Assert.That(exception.Message).Contains(format.ToString());
            await Assert.That(exception.Message).Contains(CivitasIdSwedenJsonConverters.Rejection(format));
        }

        // Resolves the options registered through one overload; resolving runs every validation rule. Configuration
        // binds the format's string form: its name, or its number when it has none.
        private static CivitasIdSwedenJsonOptions Resolve(RegistrationOverload overload, PnrFormat format)
        {
            var services = new ServiceCollection();
            _ = overload switch
            {
                RegistrationOverload.Action => services.AddCivitasIdSwedenJson(o => o.PersonnummerFormat = format),
                RegistrationOverload.Configuration => services.AddCivitasIdSwedenJson(
                    new ConfigurationBuilder()
                        .AddInMemoryCollection(new Dictionary<string, string?>
                        {
                            ["PersonnummerFormat"] = format.ToString()
                        })
                        .Build()),
                _ => throw new UnreachableException($"Unknown overload {overload}.")
            };
            return services.BuildServiceProvider()
                .GetRequiredService<IOptions<CivitasIdSwedenJsonOptions>>().Value;
        }
    }

    public class Idempotency
    {
        [Test]
        public async Task MultipleCalls_RegisterValidatorOnce()
        {
            var services = new ServiceCollection();
            services.AddCivitasIdSwedenJson();
            services.AddCivitasIdSwedenJson();
            services.AddCivitasIdSwedenJson();

            var validators = services
                .Where(s => s.ServiceType == typeof(IValidateOptions<CivitasIdSwedenJsonOptions>)
                            && s.ImplementationType == typeof(ValidateCivitasIdSwedenJsonOptions))
                .ToList();
            await Assert.That(validators.Count).IsEqualTo(1);
        }
    }
}
