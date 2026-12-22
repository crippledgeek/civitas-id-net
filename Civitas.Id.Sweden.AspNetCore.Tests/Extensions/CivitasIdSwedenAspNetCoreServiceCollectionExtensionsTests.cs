using Civitas.Id.Sweden.AspNetCore.ExceptionHandlers;
using Civitas.Id.Sweden.AspNetCore.Extensions;
using Civitas.Id.Sweden.AspNetCore.Options;
using Civitas.Id.Sweden.Format;
using Civitas.Id.Sweden.Json.Extensions;
using Civitas.Id.Sweden.Json.Options;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.Extensions.Options;

namespace Civitas.Id.Sweden.AspNetCore.Tests.Extensions;

public class CivitasIdSwedenAspNetCoreServiceCollectionExtensionsTests
{
    public class NoArgOverload
    {
        [Test]
        public async Task RegistersDefaults()
        {
            var sp = new ServiceCollection()
                .AddCivitasIdSwedenAspNetCore()
                .BuildServiceProvider();
            var opts = sp.GetRequiredService<IOptions<CivitasIdSwedenAspNetCoreOptions>>().Value;
            await Assert.That(opts.JsonFormat).IsNull();
            await Assert.That(opts.RedactInput).IsNull();
            await Assert.That(opts.ProblemDetailsTypeBaseUri).IsEqualTo("https://civitas-id.dev/errors/");
        }

        [Test]
        public async Task RegistersExceptionHandler()
        {
            var services = new ServiceCollection();
            services.AddLogging();
            services.AddCivitasIdSwedenAspNetCore();
            var sp = services.BuildServiceProvider();
            var handlers = sp.GetServices<IExceptionHandler>().ToList();
            await Assert.That(handlers).IsNotEmpty();
        }
    }

    public class ActionOverload
    {
        [Test]
        public async Task NullServices_Throws()
        {
            await Assert.That(() =>
                    ((IServiceCollection)null!).AddCivitasIdSwedenAspNetCore(_ => { }))
                .Throws<ArgumentNullException>();
        }

        [Test]
        public async Task NullConfigure_Throws()
        {
            await Assert.That(() =>
                    new ServiceCollection().AddCivitasIdSwedenAspNetCore((Action<CivitasIdSwedenAspNetCoreOptions>)null!))
                .Throws<ArgumentNullException>();
        }
    }

    public class ConfigurationOverload
    {
        [Test]
        public async Task NullServices_Throws()
        {
            var cfg = new ConfigurationBuilder().Build();
            await Assert.That(() =>
                    ((IServiceCollection)null!).AddCivitasIdSwedenAspNetCore(cfg))
                .Throws<ArgumentNullException>();
        }

        [Test]
        public async Task NullSection_Throws()
        {
            await Assert.That(() =>
                    new ServiceCollection().AddCivitasIdSwedenAspNetCore((IConfiguration)null!))
                .Throws<ArgumentNullException>();
        }
    }

    public class Idempotency
    {
        [Test]
        public async Task MultipleCalls_RegisterExceptionHandlerOnce()
        {
            var services = new ServiceCollection();
            services.AddLogging();
            services.AddCivitasIdSwedenAspNetCore();
            services.AddCivitasIdSwedenAspNetCore();
            services.AddCivitasIdSwedenAspNetCore();

            var sp = services.BuildServiceProvider();
            var handlers = sp.GetServices<IExceptionHandler>()
                .OfType<InvalidIdNumberExceptionHandler>()
                .ToList();
            await Assert.That(handlers.Count).IsEqualTo(1);
        }

        // Resolving runs every registered rule, so a rule registered twice reports its failure twice.
        [Test]
        public async Task MultipleCalls_ReportEachFailureOnce()
        {
            var services = new ServiceCollection();
            services.AddCivitasIdSwedenAspNetCore(static o =>
            {
                o.JsonFormat = PnrFormat.ShortFormat;
                o.ProblemDetailsTypeBaseUri = "errors/";
            });
            services.AddCivitasIdSwedenAspNetCore();

            var exception = await Assert
                .That(() => services.BuildServiceProvider()
                    .GetRequiredService<IOptions<CivitasIdSwedenAspNetCoreOptions>>().Value)
                .Throws<OptionsValidationException>();
            await Assert.That(exception!.Failures.Count()).IsEqualTo(2);
            await Assert.That(exception.Failures.Distinct().Count()).IsEqualTo(2);
        }

        [Test]
        public async Task MultipleCalls_AndTheJsonPackagesOwn_RegisterNoMoreValidators()
        {
            var services = new ServiceCollection().AddCivitasIdSwedenAspNetCore();
            var afterOneCall = ValidatorCount(services);

            services.AddCivitasIdSwedenAspNetCore().AddCivitasIdSwedenJson();

            await Assert.That(afterOneCall).IsGreaterThan(0);
            await Assert.That(ValidatorCount(services)).IsEqualTo(afterOneCall);
        }

        private static int ValidatorCount(IServiceCollection services) =>
            services.Count(static s =>
                s.ServiceType == typeof(IValidateOptions<CivitasIdSwedenAspNetCoreOptions>)
                || s.ServiceType == typeof(IValidateOptions<CivitasIdSwedenJsonOptions>));
    }

    public class OptionsValidation
    {
        private static readonly string DefaultBaseUri = new CivitasIdSwedenAspNetCoreOptions().ProblemDetailsTypeBaseUri;

        [Test]
        [MethodDataSource(typeof(JsonFormats), nameof(JsonFormats.AcceptedThroughEachOverload))]
        public async Task Accepts_Format(RegistrationOverload overload, PnrFormat format)
        {
            var opts = Resolve(overload, format, DefaultBaseUri);
            await Assert.That(opts.JsonFormat).IsEqualTo(format);
        }

        [Test]
        [MethodDataSource(typeof(JsonFormats), nameof(JsonFormats.RejectedThroughEachOverload))]
        public async Task Rejects_Format(RegistrationOverload overload, PnrFormat format)
        {
            var exception = await Assert
                .That(() => Resolve(overload, format, DefaultBaseUri))
                .Throws<OptionsValidationException>();
            await Assert.That(exception!.Failures).IsEquivalentTo([FailureFor(format)]);
        }

        [Test]
        [MatrixDataSource]
        public async Task Accepts_HttpAndHttpsProblemDetailsTypeBaseUri(
            [Matrix] RegistrationOverload overload,
            [Matrix(
                "https://example.com/errors/",
                "http://example.com/errors/",
                "http://localhost:5000/",
                "http://[::1]/",
                "https://example.com/my%20errors/",
                "https://example.com/@errors/")] string configured)
        {
            var opts = Resolve(overload, PnrFormat.LongFormat, configured);
            await Assert.That(opts.ProblemDetailsTypeBaseUri).IsEqualTo(configured);
        }

        [Test]
        [MatrixDataSource]
        public async Task Rejects_ProblemDetailsTypeBaseUri(
            [Matrix] RegistrationOverload overload,
            [Matrix(
                "",
                "errors/",
                "https:example.com/",
                "https://example.com/errors",
                "ftp://example.com/errors/",
                "file:///etc/passwd/",
                "https://user@example.com/errors/",
                "https://user:pass@example.com/errors/",
                "https://@example.com/errors/",
                " https://example.com/errors/",
                "https://example.com/my errors/",
                "https://example.com/my\terrors/",
                "https://example.com/my\u00A0errors/",
                "https://example.com/my\u200Berrors/",
                "https://example.com/fel-på-numret/",
                "https://exämple.com/errors/",
                "https://example.com/<errors>/",
                "https://example.com/%zz/",
                "https://example.com/?a=/",
                "https://example.com/#a/")] string configured)
        {
            var exception = await Assert
                .That(() => Resolve(overload, PnrFormat.LongFormat, configured))
                .Throws<OptionsValidationException>();
            await Assert.That(exception!.Failures.Count()).IsEqualTo(1);
            await Assert.That(exception.Message).Contains("ProblemDetailsTypeBaseUri must be an absolute https or http URI");
        }

        [Test]
        public async Task Rejects_NullProblemDetailsTypeBaseUri()
        {
            var exception = await Assert
                .That(() => Resolve(RegistrationOverload.Action, PnrFormat.LongFormat, null!))
                .Throws<OptionsValidationException>();
            await Assert.That(exception!.Failures.Count()).IsEqualTo(1);
        }

        // The generated binder skips a null value, where the reflection binder assigned it.
        [Test]
        public async Task NullProblemDetailsTypeBaseUriInConfiguration_KeepsDefault()
        {
            var opts = Resolve(RegistrationOverload.Configuration, PnrFormat.LongFormat, null!);
            await Assert.That(opts.ProblemDetailsTypeBaseUri).IsEqualTo(DefaultBaseUri);
        }

        // The generated binder skips an empty value, where the reflection binder threw.
        [Test]
        public async Task EmptyJsonFormatInConfiguration_KeepsDefault()
        {
            var configuration = new ConfigurationBuilder()
                .AddInMemoryCollection(new Dictionary<string, string?>
                {
                    [nameof(CivitasIdSwedenAspNetCoreOptions.JsonFormat)] = ""
                })
                .Build();
            var opts = new ServiceCollection().AddCivitasIdSwedenAspNetCore(configuration).BuildServiceProvider()
                .GetRequiredService<IOptions<CivitasIdSwedenAspNetCoreOptions>>().Value;
            await Assert.That(opts.JsonFormat).IsNull();
        }

        // What a user sees when a host starts with a rejected format: JsonFormatSetup reads these options
        // first, so the one failure is this package's JsonFormat rule.
        [Test]
        [MatrixDataSource]
        public async Task HostStart_RejectsFormat([Matrix] RegistrationOverload overload)
        {
            const PnrFormat format = PnrFormat.ShortFormat;
            await HostStart.AssertFailsValidation(
                services => AspNetCoreRegistration.Register(services, overload, format), FailureFor(format)).ConfigureAwait(false);
        }

        private static string FailureFor(PnrFormat format) =>
            JsonFormats.FailureFor(nameof(CivitasIdSwedenAspNetCoreOptions.JsonFormat), format);

        // Resolves the options registered through one overload; resolving runs every validation rule. The base URI
        // goes in as a string because the option is one, and the trailing-slash rule reads that string.
        private static CivitasIdSwedenAspNetCoreOptions Resolve(
            RegistrationOverload overload, PnrFormat format, string configured)
        {
            var services = new ServiceCollection();
            var wanted = new CivitasIdSwedenAspNetCoreOptions { JsonFormat = format, ProblemDetailsTypeBaseUri = configured };
            AspNetCoreRegistration.Register(services, overload, wanted);
            return services.BuildServiceProvider()
                .GetRequiredService<IOptions<CivitasIdSwedenAspNetCoreOptions>>().Value;
        }
    }

    public class CrossPackageBridge
    {
        [Test]
        [MethodDataSource(typeof(JsonFormats), nameof(JsonFormats.AcceptedFormats))]
        public async Task JsonFormat_PropagatesTo_CivitasIdSwedenJsonOptions(PnrFormat format)
        {
            var sp = new ServiceCollection()
                .AddCivitasIdSwedenAspNetCore(o => o.JsonFormat = format)
                .BuildServiceProvider();
            var jsonOpts = sp.GetRequiredService<IOptions<CivitasIdSwedenJsonOptions>>().Value;
            await Assert.That(jsonOpts.PersonnummerFormat).IsEqualTo(format);
        }

        // Whichever package is registered first, an unset JsonFormat leaves the Json package's format alone.
        [Test]
        [Arguments(true)]
        [Arguments(false)]
        public async Task UnsetJsonFormat_KeepsTheJsonPackagesFormat(bool jsonPackageFirst)
        {
            var format = JsonPackageFormatAfter(jsonPackageFirst, static s => s.AddCivitasIdSwedenAspNetCore());
            await Assert.That(format).IsEqualTo(JsonPackageFormat);
        }

        [Test]
        [Arguments(true)]
        [Arguments(false)]
        public async Task SetJsonFormat_ReplacesTheJsonPackagesFormat(bool jsonPackageFirst)
        {
            const PnrFormat set = PnrFormat.ShortFormatWithSeparator;
            var format = JsonPackageFormatAfter(
                jsonPackageFirst, static s => s.AddCivitasIdSwedenAspNetCore(static o => o.JsonFormat = set));
            await Assert.That(format).IsEqualTo(set);
        }

        // A set JsonFormat does not hide a PersonnummerFormat that JSON cannot write.
        [Test]
        [Arguments(true)]
        [Arguments(false)]
        public async Task SetJsonFormat_KeepsARejectedJsonPackageFormat_ThatStopsTheApp(bool jsonPackageFirst)
        {
            const PnrFormat rejected = PnrFormat.ShortFormat;
            await HostStart.AssertFailsValidation(
                InOrder(
                    jsonPackageFirst,
                    static s => s.AddCivitasIdSwedenAspNetCore(static o => o.JsonFormat = PnrFormat.LongFormat),
                    static s => s.AddCivitasIdSwedenJson(static o => o.PersonnummerFormat = rejected)),
                JsonFormats.FailureFor(nameof(CivitasIdSwedenJsonOptions.PersonnummerFormat), rejected)).ConfigureAwait(false);
        }

        // A named instance is one the app configures and reads itself.
        [Test]
        public async Task SetJsonFormat_LeavesNamedJsonOptionsAlone()
        {
            const string name = "export";
            var sp = new ServiceCollection()
                .AddCivitasIdSwedenAspNetCore(static o => o.JsonFormat = PnrFormat.ShortFormatWithSeparator)
                .Configure<CivitasIdSwedenJsonOptions>(name, static o => o.PersonnummerFormat = JsonPackageFormat)
                .BuildServiceProvider();
            var named = sp.GetRequiredService<IOptionsMonitor<CivitasIdSwedenJsonOptions>>().Get(name);
            await Assert.That(named.PersonnummerFormat).IsEqualTo(JsonPackageFormat);
        }

        private const PnrFormat JsonPackageFormat = PnrFormat.LongFormatWithSeparator;

        private static PnrFormat JsonPackageFormatAfter(
            bool jsonPackageFirst, Func<IServiceCollection, IServiceCollection> addAspNetCore)
        {
            var services = new ServiceCollection();
            InOrder(
                jsonPackageFirst,
                addAspNetCore,
                static s => s.AddCivitasIdSwedenJson(static o => o.PersonnummerFormat = JsonPackageFormat))(services);
            return services.BuildServiceProvider()
                .GetRequiredService<IOptions<CivitasIdSwedenJsonOptions>>().Value.PersonnummerFormat;
        }

        // Registers both packages, the Json package's first or last.
        private static Action<IServiceCollection> InOrder(
            bool jsonPackageFirst,
            Func<IServiceCollection, IServiceCollection> addAspNetCore,
            Func<IServiceCollection, IServiceCollection> addJson) =>
            services => _ = jsonPackageFirst ? addAspNetCore(addJson(services)) : addJson(addAspNetCore(services));

        [Test]
        public async Task NoFormatSet_JsonOptionsWriteLongFormat()
        {
            var sp = new ServiceCollection()
                .AddCivitasIdSwedenAspNetCore()
                .BuildServiceProvider();
            var jsonOpts = sp.GetRequiredService<IOptions<CivitasIdSwedenJsonOptions>>().Value;
            await Assert.That(jsonOpts.PersonnummerFormat).IsEqualTo(PnrFormat.LongFormat);
        }
    }
}
