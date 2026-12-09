using System.Diagnostics;
using Civitas.Id.Sweden.AspNetCore.ExceptionHandlers;
using Civitas.Id.Sweden.AspNetCore.Extensions;
using Civitas.Id.Sweden.AspNetCore.Options;
using Civitas.Id.Sweden.Format;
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
            await Assert.That(opts.JsonFormat).IsEqualTo(PnrFormat.LongFormat);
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

        [Test]
        public async Task MultipleCalls_RegisterValidatorOnce()
        {
            var services = new ServiceCollection();
            services.AddCivitasIdSwedenAspNetCore();
            services.AddCivitasIdSwedenAspNetCore();

            var validators = services
                .Where(s => s.ServiceType == typeof(IValidateOptions<CivitasIdSwedenAspNetCoreOptions>)
                            && s.ImplementationType == typeof(ValidateCivitasIdSwedenAspNetCoreOptions))
                .ToList();
            await Assert.That(validators.Count).IsEqualTo(1);
        }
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
            await Assert.That(exception!.Message).Contains("JsonFormat ");
            await Assert.That(exception.Message).Contains(format.ToString());
        }

        [Test]
        [MatrixDataSource]
        public async Task Accepts_HttpAndHttpsProblemDetailsTypeBaseUri(
            [Matrix] RegistrationOverload overload,
            [Matrix("https://example.com/errors/", "http://example.com/errors/")] string configured)
        {
            var opts = Resolve(overload, PnrFormat.LongFormat, configured);
            await Assert.That(opts.ProblemDetailsTypeBaseUri).IsEqualTo(configured);
        }

        [Test]
        [MatrixDataSource]
        public async Task Rejects_ProblemDetailsTypeBaseUri(
            [Matrix] RegistrationOverload overload,
            [Matrix(
                "errors/",
                "https://example.com/errors",
                "ftp://example.com/errors/",
                "file:///etc/passwd/",
                "https://user@example.com/errors/",
                "https://user:pass@example.com/errors/")] string configured)
        {
            var exception = await Assert
                .That(() => Resolve(overload, PnrFormat.LongFormat, configured))
                .Throws<OptionsValidationException>();
            await Assert.That(exception!.Message).Contains("ProblemDetailsTypeBaseUri must be an absolute https or http URI");
        }

        // What a user sees when a host starts with a rejected format: the bridge into the Json options reads these
        // options first, so every failure is this package's JsonFormat rule.
        [Test]
        [MatrixDataSource]
        public async Task HostStart_RejectsFormat([Matrix] RegistrationOverload overload)
        {
            const PnrFormat format = PnrFormat.ShortFormat;
            using var host = new HostBuilder()
                .ConfigureServices(services => Register(services, overload, Configured(format, DefaultBaseUri)))
                .Build();

            var start = host.StartAsync();
            var exception = await Assert.That(() => start).Throws<AggregateException>();

            await Assert.That(exception!.InnerExceptions).IsNotEmpty();
            foreach (var inner in exception.InnerExceptions)
            {
                await Assert.That(inner).IsTypeOf<OptionsValidationException>();
                await Assert.That(inner.Message).Contains("JsonFormat ");
                await Assert.That(inner.Message).Contains(format.ToString());
            }
        }

        // Resolves the options registered through one overload; resolving runs every validation rule. The base URI
        // goes in as a string because the option is one, and the trailing-slash rule reads that string.
        private static CivitasIdSwedenAspNetCoreOptions Resolve(
            RegistrationOverload overload, PnrFormat format, string configured)
        {
            var services = new ServiceCollection();
            Register(services, overload, Configured(format, configured));
            return services.BuildServiceProvider()
                .GetRequiredService<IOptions<CivitasIdSwedenAspNetCoreOptions>>().Value;
        }

        private static CivitasIdSwedenAspNetCoreOptions Configured(PnrFormat format, string configured) =>
            new() { JsonFormat = format, ProblemDetailsTypeBaseUri = configured };

        // Registers through one overload the format and base URI of wanted. Configuration binds the format's string
        // form: its name, or its number when it has none.
        private static void Register(
            IServiceCollection services, RegistrationOverload overload, CivitasIdSwedenAspNetCoreOptions wanted)
        {
            _ = overload switch
            {
                RegistrationOverload.Action => services.AddCivitasIdSwedenAspNetCore(o =>
                {
                    o.JsonFormat = wanted.JsonFormat;
                    o.ProblemDetailsTypeBaseUri = wanted.ProblemDetailsTypeBaseUri;
                }),
                RegistrationOverload.Configuration => services.AddCivitasIdSwedenAspNetCore(
                    new ConfigurationBuilder()
                        .AddInMemoryCollection(new Dictionary<string, string?>
                        {
                            ["JsonFormat"] = wanted.JsonFormat.ToString(),
                            ["ProblemDetailsTypeBaseUri"] = wanted.ProblemDetailsTypeBaseUri
                        })
                        .Build()),
                _ => throw new UnreachableException($"Unknown overload {overload}.")
            };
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

        [Test]
        public async Task DefaultJsonFormat_PropagatesTo_CivitasIdSwedenJsonOptions()
        {
            var sp = new ServiceCollection()
                .AddCivitasIdSwedenAspNetCore()
                .BuildServiceProvider();
            var jsonOpts = sp.GetRequiredService<IOptions<CivitasIdSwedenJsonOptions>>().Value;
            await Assert.That(jsonOpts.PersonnummerFormat).IsEqualTo(PnrFormat.LongFormat);
        }
    }
}
