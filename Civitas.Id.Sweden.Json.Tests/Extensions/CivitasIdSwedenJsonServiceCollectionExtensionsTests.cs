using System.Diagnostics;
using Civitas.Id.Sweden.Format;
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
            await Assert.That(opts.OrganisationIdLongFormat).IsTrue();
        }
    }

    public class ActionOverload
    {
        [Test]
        public async Task AppliesConfiguration()
        {
            var sp = new ServiceCollection()
                .AddCivitasIdSwedenJson(o => o.PersonnummerFormat = PnrFormat.ShortFormat)
                .BuildServiceProvider();
            var opts = sp.GetRequiredService<IOptions<CivitasIdSwedenJsonOptions>>().Value;
            await Assert.That(opts.PersonnummerFormat).IsEqualTo(PnrFormat.ShortFormat);
        }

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

    public class ConfigurationOverload
    {
        [Test]
        public async Task BindsFromInMemory()
        {
            var cfg = new ConfigurationBuilder()
                .AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["PersonnummerFormat"] = "ShortFormat",
                    ["OrganisationIdLongFormat"] = "false"
                })
                .Build();
            var sp = new ServiceCollection()
                .AddCivitasIdSwedenJson(cfg)
                .BuildServiceProvider();
            var opts = sp.GetRequiredService<IOptions<CivitasIdSwedenJsonOptions>>().Value;
            await Assert.That(opts.PersonnummerFormat).IsEqualTo(PnrFormat.ShortFormat);
            await Assert.That(opts.OrganisationIdLongFormat).IsFalse();
        }
    }

    public class OptionsValidation
    {
        [Test]
        [MatrixDataSource]
        public async Task Accepts_FormatsJsonCanWrite(
            [Matrix] RegistrationOverload overload,
            [Matrix(PnrFormat.LongFormat, PnrFormat.ShortFormat)] PnrFormat format)
        {
            var opts = Resolve(overload, format);
            await Assert.That(opts.PersonnummerFormat).IsEqualTo(format);
        }

        [Test]
        [MatrixDataSource]
        public async Task Rejects_ShortFormatWithSeparator([Matrix] RegistrationOverload overload)
        {
            var exception = await Assert
                .That(() => Resolve(overload, PnrFormat.ShortFormatWithSeparator))
                .Throws<OptionsValidationException>();
            await Assert.That(exception!.Message).Contains("PersonnummerFormat");
        }

        // Resolves the options registered through one overload; resolving runs every validation rule.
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
