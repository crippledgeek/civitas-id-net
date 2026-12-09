using System.Text.Json;
using Civitas.Id.Sweden.Core;
using Civitas.Id.Sweden.Format;

namespace Civitas.Id.Sweden.AspNetCore.Tests.Json;

// Verify.TUnit auto-initializes via [ModuleInitializer]; no [UsesVerify] needed.
public sealed class FormatAwareConverterSnapshots
{
    [Test]
    [MethodDataSource(typeof(JsonFormats), nameof(JsonFormats.AcceptedFormats))]
    public async Task PersonalId_InTheConfiguredFormat(PnrFormat format)
    {
        await using var provider = FormatAwareConverterTests.Provider(
            RegistrationOverload.Action, format, FormatAwareConverterTests.Clock);
        var json = JsonSerializer.Serialize(
            PersonalId.Parse(OfficialNumbers.Modern.Long), FormatAwareConverterTests.HttpSerializer(provider));
        await Verify(json).UseFileName($"{format}_PersonalId");
    }
}
