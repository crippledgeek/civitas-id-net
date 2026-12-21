using Civitas.Id.Sweden.AspNetCore.Options;

namespace Civitas.Id.Sweden.AspNetCore.Tests.Options;

public class CivitasIdSwedenAspNetCoreOptionsTests
{
    public class Defaults
    {
        [Test]
        public async Task JsonFormat_DefaultsTo_Null()
        {
            var opts = new CivitasIdSwedenAspNetCoreOptions();
            await Assert.That(opts.JsonFormat).IsNull();
        }

        [Test]
        public async Task RedactInput_DefaultsTo_Null()
        {
            var opts = new CivitasIdSwedenAspNetCoreOptions();
            await Assert.That(opts.RedactInput).IsNull();
        }
    }
}
