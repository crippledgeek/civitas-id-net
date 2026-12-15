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
}
