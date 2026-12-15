using System.Diagnostics.CodeAnalysis;
using Civitas.Id.Sweden.Json.Options;
using JetBrains.Annotations;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace Civitas.Id.Sweden.Json.Extensions;

/// <summary>
/// Extension methods for registering the Civitas.Id.Sweden System.Text.Json integration.
/// </summary>
[PublicAPI]
[SuppressMessage(
    "Design", "CA1034:Nested types should not be visible",
    Justification = "C# 14 'extension(T)' block is compiled to a nested type by the language; not authored by us.")]
public static class CivitasIdSwedenJsonServiceCollectionExtensions
{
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
        /// For AOT-safe publishing, the consumer csproj must set
        /// <c>&lt;EnableConfigurationBindingGenerator&gt;true&lt;/EnableConfigurationBindingGenerator&gt;</c>.
        /// </remarks>
        [RequiresUnreferencedCode("Binds CivitasIdSwedenJsonOptions from configuration. Enable the configuration binding source generator (<EnableConfigurationBindingGenerator>true</EnableConfigurationBindingGenerator>) for AOT/trim-safe builds.")]
        [RequiresDynamicCode("Binds CivitasIdSwedenJsonOptions from configuration. Enable the configuration binding source generator (<EnableConfigurationBindingGenerator>true</EnableConfigurationBindingGenerator>) for AOT/trim-safe builds.")]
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

    /// <summary>
    /// Applies the rules every registration validates: <see cref="CivitasIdSwedenJsonOptions.PersonnummerFormat"/>
    /// is a format JSON can write. They run at startup.
    /// </summary>
    private static OptionsBuilder<CivitasIdSwedenJsonOptions> WithRules(
        this OptionsBuilder<CivitasIdSwedenJsonOptions> builder)
    {
        builder.Services.AddSingleton<IValidateOptions<CivitasIdSwedenJsonOptions>>(
            new PersonnummerFormatRule(builder.Name));
        return builder.ValidateOnStart();
    }
}
