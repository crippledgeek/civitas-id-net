using System.Text.Json;
using System.Text.Json.Serialization;
using Civitas.Id.Sweden.Core;
using Civitas.Id.Sweden.Json.Converters;

namespace Civitas.Id.Sweden.Json.Tests.Converters;

/// <summary>The two converters for <see cref="SwedishOfficialId" />, by the format they write a person's number in.</summary>
public enum PolymorphicConverter
{
    /// <summary><see cref="SwedishOfficialIdLongFormatJsonConverter" />.</summary>
    LongFormat,

    /// <summary><see cref="SwedishOfficialIdShortFormatJsonConverter" />.</summary>
    ShortFormat
}

/// <summary>The converter each <see cref="PolymorphicConverter" /> names.</summary>
internal static class PolymorphicConverters
{
    private static readonly JsonSerializerOptions LongFormatOptions = OptionsWith(PolymorphicConverter.LongFormat);
    private static readonly JsonSerializerOptions ShortFormatOptions = OptionsWith(PolymorphicConverter.ShortFormat);

    /// <summary>Shared serializer options holding only the converter <paramref name="kind" /> names.</summary>
    public static JsonSerializerOptions Options(PolymorphicConverter kind)
    {
        return kind == PolymorphicConverter.LongFormat ? LongFormatOptions : ShortFormatOptions;
    }

    /// <summary>A new instance of the converter <paramref name="kind" /> names.</summary>
    private static JsonConverter<SwedishOfficialId> Create(PolymorphicConverter kind)
    {
        return kind switch
        {
            PolymorphicConverter.LongFormat => new SwedishOfficialIdLongFormatJsonConverter(),
            PolymorphicConverter.ShortFormat => new SwedishOfficialIdShortFormatJsonConverter(),
            _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, null)
        };
    }

    private static JsonSerializerOptions OptionsWith(PolymorphicConverter kind)
    {
        return new JsonSerializerOptions { Converters = { Create(kind) } };
    }
}
