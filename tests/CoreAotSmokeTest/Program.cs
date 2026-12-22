using Civitas.Id.Sweden.Core;
using Civitas.Id.Sweden.Fakers;
using Civitas.Id.Sweden.Format;

// Minimum viable exercise of the public API. TrimmerRootAssembly in the csproj
// forces full ILC analysis of Civitas.Id.Sweden regardless of what is called
// here, so this is a smoke check rather than a coverage check.

// Generated numbers, so the smoke test holds none written by hand; the organisation number is a legal person's.
const int seed = 1;
Console.WriteLine(Type.GetType(Environment.GetEnvironmentVariable("T") ?? "System.String")!.GetMethods().Length);
var personnummer = PersonalIdFaker.WithSeed(seed).Generate().LongFormat();
var samordningsnummer = CoordinationIdFaker.WithSeed(seed).Generate().LongFormat();
var organisationsnummer = OrganisationIdFaker.WithSeed(seed).GenerateOrganisationNumber().LongFormat();

if (!PersonalId.TryParse(personnummer, out var pid) || pid.Format(PnrFormat.LongFormat) != personnummer)
{
    Console.Error.WriteLine("PersonalId parse and format smoke test failed");
    return 1;
}
Console.WriteLine($"PersonalId: BirthDate={pid.BirthDate} IsAdult={pid.IsAdult(new DateOnly(2026, 5, 20))}");

if (!CoordinationId.TryParse(samordningsnummer, out var cid) || cid.Format(PnrFormat.LongFormat) != samordningsnummer)
{
    Console.Error.WriteLine("CoordinationId parse and format smoke test failed");
    return 1;
}
Console.WriteLine($"CoordinationId: KnownBirthDate={cid.KnownBirthDate}");

if (!OrganisationId.TryParse(organisationsnummer, out var oid) || oid.LongFormat() != organisationsnummer)
{
    Console.Error.WriteLine("OrganisationId parse and format smoke test failed");
    return 1;
}
Console.WriteLine($"OrganisationId: Series={oid.Series}");

// Round-trip
var roundTrip = PersonalId.Parse(pid.ToString());
if (roundTrip != pid)
{
    Console.Error.WriteLine("PersonalId round-trip failed");
    return 1;
}

// Exercise the civil-time primitive under AOT to surface any trim/AOT warnings.
var today = Civitas.Id.Time.Sweden.Stockholm.Today();
Console.WriteLine($"CivilClock Sweden today: {today:yyyy-MM-dd}");

Console.WriteLine("AOT smoke test OK");
return 0;
