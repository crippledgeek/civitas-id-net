using Civitas.Id.Sweden.Format;
using Civitas.Id.Sweden.Json.Options;

namespace Civitas.Id.Sweden.Json.Tests.Options;

public class CivitasIdSwedenJsonOptionsTests
{
    public class Defaults
    {
        [Test]
        public async Task PersonnummerFormat_DefaultsTo_LongFormat()
        {
            var opts = new CivitasIdSwedenJsonOptions();
            await Assert.That(opts.PersonnummerFormat).IsEqualTo(PnrFormat.LongFormat);
        }
    }

    public class Validator
    {
        // The attribute validator checks only that the format is defined; which formats JSON can write is the
        // registration's rule, tested through AddCivitasIdSwedenJson.
        [Test]
        [MatrixDataSource]
        public async Task Accepts_EveryDefinedFormat([Matrix] PnrFormat format)
        {
            var v = new ValidateCivitasIdSwedenJsonOptions();
            var result = v.Validate(name: null,
                options: new CivitasIdSwedenJsonOptions { PersonnummerFormat = format });
            await Assert.That(result.Succeeded).IsTrue();
        }

        [Test]
        public async Task Rejects_OutOfRangeEnumValue()
        {
            var v = new ValidateCivitasIdSwedenJsonOptions();
            var result = v.Validate(name: null,
                options: new CivitasIdSwedenJsonOptions { PersonnummerFormat = (PnrFormat)999 });
            await Assert.That(result.Failed).IsTrue();
        }
    }
}
