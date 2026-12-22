using Civitas.Id.Sweden.Core;
using Dapper;

namespace Civitas.Id.Sweden.Dapper.Tests.Setup;

public class CivitasIdSwedenDapperSetupTests
{
    public class RegisterBehavior
    {
        [Test]
        public async Task Register_AddsAHandlerForEachIdType()
        {
            CivitasIdSwedenDapperSetup.Register();

            await Assert.That(SqlMapper.HasTypeHandler(typeof(PersonalId))).IsTrue();
            await Assert.That(SqlMapper.HasTypeHandler(typeof(CoordinationId))).IsTrue();
            await Assert.That(SqlMapper.HasTypeHandler(typeof(OrganisationId))).IsTrue();
        }

        // Dapper's AddTypeHandler replaces the handler registered for a type, so a second call changes nothing.
        [Test]
        public async Task Register_Twice_KeepsAHandlerForEachIdType()
        {
            CivitasIdSwedenDapperSetup.Register();
            CivitasIdSwedenDapperSetup.Register();

            await Assert.That(SqlMapper.HasTypeHandler(typeof(PersonalId))).IsTrue();
            await Assert.That(SqlMapper.HasTypeHandler(typeof(CoordinationId))).IsTrue();
            await Assert.That(SqlMapper.HasTypeHandler(typeof(OrganisationId))).IsTrue();
        }
    }
}
