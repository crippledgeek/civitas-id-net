using Civitas.Id.Sweden.Json.Options;
using JetBrains.Annotations;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;

namespace Civitas.Id.Sweden.Json.Extensions;

/// <summary>
/// Extension methods for registering the Civitas.Id.Sweden System.Text.Json integration.
/// </summary>
[PublicAPI]
public static class CivitasIdSwedenJsonServiceCollectionExtensions
{
    // CA1034 reports the nested type the compiler emits for an extension block, which no code here declares. The
    // .NET 10 analyzers have this false positive (dotnet/sdk#51681). Its fix, dotnet/sdk#51773, ships only in the
    // .NET 11 analyzers (NetAnalyzers 11.0.x), which this repository does not take while it stays on the .NET 10 LTS.
    // The .NET 10 backport is requested in dotnet/sdk#53984, still open. Remove this pragma when a .NET 10 SDK has it.
#pragma warning disable CA1034
    extension(IServiceCollection services)
    {
        /// <summary>Registers and validates <see cref="CivitasIdSwedenJsonOptions"/> with their defaults.</summary>
        /// <returns>The same service collection for chaining.</returns>
        /// <remarks>
        /// Applies the format to no serializer options: use <see cref="Converters.CivitasIdSwedenJsonConverters.Add"/>
        /// for that, or <c>AddCivitasIdSwedenAspNetCore</c> in <c>Civitas.Id.Sweden.AspNetCore</c>.
        /// </remarks>
        public IServiceCollection AddCivitasIdSwedenJson()
            => services.AddCivitasIdSwedenJson(static _ => { });

        /// <summary>Registers and validates <see cref="CivitasIdSwedenJsonOptions"/> set by a delegate.</summary>
        /// <param name="configure">A delegate that configures the options.</param>
        /// <returns>The same service collection for chaining.</returns>
        /// <remarks>
        /// Applies the format to no serializer options: use <see cref="Converters.CivitasIdSwedenJsonConverters.Add"/>
        /// for that, or <c>AddCivitasIdSwedenAspNetCore</c> in <c>Civitas.Id.Sweden.AspNetCore</c>.
        /// </remarks>
        public IServiceCollection AddCivitasIdSwedenJson(Action<CivitasIdSwedenJsonOptions> configure)
        {
            ArgumentNullException.ThrowIfNull(services);
            ArgumentNullException.ThrowIfNull(configure);

            services.AddOptions<CivitasIdSwedenJsonOptions>()
                .Configure(configure)
                .WithRules();

            return services;
        }

        /// <summary>
        /// Registers and validates <see cref="CivitasIdSwedenJsonOptions"/> bound from an
        /// <see cref="IConfiguration"/> section.
        /// </summary>
        /// <param name="section">The configuration section to bind from.</param>
        /// <returns>The same service collection for chaining.</returns>
        /// <remarks>
        /// Applies the format to no serializer options: use <see cref="Converters.CivitasIdSwedenJsonConverters.Add"/>
        /// for that, or <c>AddCivitasIdSwedenAspNetCore</c> in <c>Civitas.Id.Sweden.AspNetCore</c>.
        /// </remarks>
        public IServiceCollection AddCivitasIdSwedenJson(IConfiguration section)
        {
            ArgumentNullException.ThrowIfNull(services);
            ArgumentNullException.ThrowIfNull(section);

            services.AddOptions<CivitasIdSwedenJsonOptions>()
                .Bind(section)
                .WithRules();

            return services;
        }
    }
#pragma warning restore CA1034

    /// <summary>
    /// Applies the rules every registration validates: <see cref="CivitasIdSwedenJsonOptions.PersonnummerFormat"/>
    /// is a format JSON can write. They are registered once, however often this is called, and run at startup.
    /// </summary>
    private static OptionsBuilder<CivitasIdSwedenJsonOptions> WithRules(
        this OptionsBuilder<CivitasIdSwedenJsonOptions> builder)
    {
        builder.Services.TryAddEnumerable(
            ServiceDescriptor.Singleton<IValidateOptions<CivitasIdSwedenJsonOptions>, PersonnummerFormatRule>());
        return builder.ValidateOnStart();
    }
}
