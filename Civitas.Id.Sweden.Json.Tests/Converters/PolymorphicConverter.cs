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
