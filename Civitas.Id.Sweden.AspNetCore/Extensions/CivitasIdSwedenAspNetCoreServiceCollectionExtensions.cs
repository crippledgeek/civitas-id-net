using Civitas.Id.Sweden.AspNetCore.ExceptionHandlers;
using Civitas.Id.Sweden.AspNetCore.Json;
using Civitas.Id.Sweden.AspNetCore.ModelBinding;
using Civitas.Id.Sweden.AspNetCore.Options;
using Civitas.Id.Sweden.Json.Extensions;
using Civitas.Id.Sweden.Json.Options;
using JetBrains.Annotations;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Json;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;

namespace Civitas.Id.Sweden.AspNetCore.Extensions;

// ReSharper disable ConvertToExtensionBlock
// Rationale: C# 14 extension(T) syntax triggers CA1034 false positive
// (dotnet/sdk#51681 fix is .NET 11 SDK only). Microsoft has not migrated
// its own DI extension methods to the new syntax. IL is identical.

/// <summary>
/// Extension methods for registering the Civitas.Id.Sweden ASP.NET Core integration.
/// </summary>
[PublicAPI]
public static class CivitasIdSwedenAspNetCoreServiceCollectionExtensions
{
    /// <summary>
    /// Adds Civitas.Id.Sweden ASP.NET Core integration with default options.
    /// </summary>
    /// <param name="services">The service collection to extend.</param>
    /// <returns>The same service collection for chaining.</returns>
    /// <remarks>
    /// Registers: <c>ProblemDetails</c>, the
    /// <see cref="InvalidIdNumberExceptionHandler"/>, the ID
    /// converters bridged onto the ASP.NET Core JSON pipeline, MVC binding messages
    /// for the ID types that leave the rejected value out, validation
    /// for <see cref="CivitasIdSwedenAspNetCoreOptions"/>, and, for the whole app, a status
    /// selector that answers <see cref="BadHttpRequestException"/> with its own status unless
    /// the app configures <c>StatusCodeSelector</c>, <c>ExceptionHandler</c> or
    /// <c>ExceptionHandlingPath</c>.
    /// <para>
    /// Every 400 <c>ProblemDetails</c> of the app, not only those about IDs, whose <c>type</c> is
    /// empty or ASP.NET Core's default gets
    /// <see cref="CivitasIdSwedenAspNetCoreOptions.ProblemDetailsTypeBaseUri"/> + <c>bad-request</c>
    /// as its <c>type</c>. The app's own <c>CustomizeProblemDetails</c> runs afterwards.
    /// </para>
    /// <para>
    /// OpenAPI schema metadata is OPT-IN; call
    /// <c>builder.Services.AddOpenApi(opts =&gt; opts.AddCivitasIdSwedenSchemas())</c>
    /// to enrich the emitted document.
    /// </para>
    /// </remarks>
    public static IServiceCollection AddCivitasIdSwedenAspNetCore(this IServiceCollection services)
        => services.AddCivitasIdSwedenAspNetCore(static _ => { });

    /// <summary>
    /// Adds Civitas.Id.Sweden ASP.NET Core integration with custom options.
    /// </summary>
    /// <param name="services">The service collection to extend.</param>
    /// <param name="configure">A delegate that configures the options.</param>
    /// <returns>The same service collection for chaining.</returns>
    /// <remarks>
    /// Sets the <c>type</c> of every 400 <c>ProblemDetails</c> of the app, as described for
    /// <see cref="AddCivitasIdSwedenAspNetCore(IServiceCollection)"/>.
    /// <para>
    /// OpenAPI schema metadata is opt-in. Call
    /// <c>builder.Services.AddOpenApi(opts =&gt; opts.AddCivitasIdSwedenSchemas())</c>
    /// to register the schema transformer that enriches the emitted document.
    /// </para>
    /// </remarks>
    public static IServiceCollection AddCivitasIdSwedenAspNetCore(
        this IServiceCollection services,
        Action<CivitasIdSwedenAspNetCoreOptions> configure)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configure);

        RegisterInfrastructure(services);

        services.AddOptions<CivitasIdSwedenAspNetCoreOptions>()
            .Configure(configure);

        return services;
    }

    /// <summary>
    /// Adds Civitas.Id.Sweden ASP.NET Core integration, binding options from the
    /// supplied configuration <paramref name="section"/>.
    /// </summary>
    /// <param name="services">The service collection to extend.</param>
    /// <param name="section">The configuration section to bind from.</param>
    /// <returns>The same service collection for chaining.</returns>
    /// <remarks>
    /// <para>
    /// Note: <see cref="CivitasIdSwedenAspNetCoreOptions.RedactInput"/> is a delegate
    /// and is therefore NOT bound from JSON config; it stays <see langword="null"/>
    /// on this overload. Use the <see cref="Action{T}"/> overload to set it.
    /// </para>
    /// <para>
    /// Sets the <c>type</c> of every 400 <c>ProblemDetails</c> of the app, as described for
    /// <see cref="AddCivitasIdSwedenAspNetCore(IServiceCollection)"/>.
    /// </para>
    /// <para>
    /// OpenAPI schema metadata is opt-in. Call
    /// <c>builder.Services.AddOpenApi(opts =&gt; opts.AddCivitasIdSwedenSchemas())</c>
    /// to register the schema transformer that enriches the emitted document.
    /// </para>
    /// </remarks>
    public static IServiceCollection AddCivitasIdSwedenAspNetCore(
        this IServiceCollection services,
        IConfiguration section)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(section);

        RegisterInfrastructure(services);

        services.AddOptions<CivitasIdSwedenAspNetCoreOptions>()
            .Bind(section);

        return services;
    }

    private static void RegisterInfrastructure(IServiceCollection services)
    {
        services.AddProblemDetails();
        services.TryAddEnumerable(ServiceDescriptor.Singleton<
            IPostConfigureOptions<ProblemDetailsOptions>,
            BadRequestTypeSetup>());

        services.TryAddSingleton<InvalidIdProblemWriter>();

        // Use TryAddEnumerable for true idempotency on IExceptionHandler
        // (services.AddExceptionHandler<T> uses AddSingleton which would duplicate).
        services.TryAddEnumerable(ServiceDescriptor.Singleton<
            IExceptionHandler,
            InvalidIdNumberExceptionHandler>());

        services.TryAddEnumerable(ServiceDescriptor.Singleton<
            IPostConfigureOptions<ExceptionHandlerOptions>,
            BadRequestStatusSetup>());

        services.TryAddEnumerable(ServiceDescriptor.Singleton<
            IValidateOptions<CivitasIdSwedenAspNetCoreOptions>,
            AspNetCoreOptionsRules>());

        // NOTE: NO services.AddOpenApi(...) — opt-in via
        // OpenApiOptions.AddCivitasIdSwedenSchemas(). AddOpenApi() is not
        // idempotent across document names and calling it from library code
        // can silently conflict with the consumer's named documents
        // (OpenTelemetry rationale: library authors register transformers,
        // never call AddOpenApi() / AddOpenTelemetry()).

        // The Json options are validated at startup, and JsonFormatSetup reads this package's options to fill them, so
        // this package's rules run then too. ValidateOnStart here as well would report each failure twice.
        services.AddCivitasIdSwedenJson();
        services.TryAddEnumerable(ServiceDescriptor.Singleton<
            IPostConfigureOptions<CivitasIdSwedenJsonOptions>,
            JsonFormatSetup>());

        services.TryAddEnumerable(ServiceDescriptor.Singleton<
            IConfigureOptions<JsonOptions>,
            CivitasIdHttpJsonOptionsSetup>());

        // Mirror onto Mvc.JsonOptions so SystemTextJsonInputFormatter
        // (MVC [FromBody]) sees the converters. Safe no-op when AddControllers()
        // is never called: Mvc.JsonOptions is never resolved → Configure never fires.
        services.TryAddEnumerable(ServiceDescriptor.Singleton<
            IConfigureOptions<Microsoft.AspNetCore.Mvc.JsonOptions>,
            CivitasIdMvcJsonOptionsSetup>());

        // A no-op without AddControllers(), as above: MvcOptions is never resolved.
        services.TryAddEnumerable(ServiceDescriptor.Singleton<
            IConfigureOptions<Microsoft.AspNetCore.Mvc.MvcOptions>,
            IdBindingMessageSetup>());

        services.AddHostedService<Hosting.CivitasIdSwedenStartupValidator>();
    }
}
