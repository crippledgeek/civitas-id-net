using System.Text.Json;
using Civitas.Id.Sweden.Format;
using Civitas.Id.Sweden.Json;
using Civitas.Id.Sweden.Json.Converters;

namespace Civitas.Id.Sweden.AspNetCore.Json;

/// <summary>
/// Installs the Civitas.Id.Sweden source-gen contexts and the ID converters onto a
/// <see cref="JsonSerializerOptions"/> instance. Shared between <see cref="CivitasIdHttpJsonOptionsSetup"/>
/// (minimal API) and <see cref="CivitasIdMvcJsonOptionsSetup"/> (MVC).
/// </summary>
internal static class ConverterInstaller
{
    /// <summary>
    /// Chains <see cref="CivitasIdSwedenJsonContext.Default"/> and <see cref="CivitasIdAspNetCoreJsonContext.Default"/>
    /// onto the type-info resolver chain and adds the converters that write persons in <paramref name="format"/>.
    /// </summary>
    /// <param name="serializer">The serializer options to install onto.</param>
    /// <param name="format">The format persons are written in; registration has validated it.</param>
    /// <param name="timeProvider">
    /// The clock that decides the inferred separator written to JSON, and the century and the latest birth date
    /// accepted of a 10-digit value read from it; <see langword="null"/> for the system clock. Route and query
    /// binding do not use it.
    /// </param>
    public static void Install(JsonSerializerOptions serializer, PnrFormat format, TimeProvider? timeProvider)
    {
        ArgumentNullException.ThrowIfNull(serializer);
        serializer.TypeInfoResolverChain.Add(CivitasIdSwedenJsonContext.Default);
        serializer.TypeInfoResolverChain.Add(CivitasIdAspNetCoreJsonContext.Default);
        CivitasIdSwedenJsonConverters.Add(serializer.Converters, format, timeProvider);
    }
}
