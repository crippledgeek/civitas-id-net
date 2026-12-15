using Civitas.Id.Sweden.AspNetCore.Options;
using Civitas.Id.Sweden.Format;

namespace Civitas.Id.Sweden.AspNetCore.Tests.Options;

public class CivitasIdSwedenAspNetCoreOptionsTests
{
    public class Defaults
    {
        [Test]
        public async Task JsonFormat_DefaultsTo_LongFormat()
        {
            var opts = new CivitasIdSwedenAspNetCoreOptions();
            await Assert.That(opts.JsonFormat).IsEqualTo(PnrFormat.LongFormat);
        }

        [Test]
        public async Task RedactInput_DefaultsTo_Null()
        {
            var opts = new CivitasIdSwedenAspNetCoreOptions();
            await Assert.That(opts.RedactInput).IsNull();
        }
    }
}
