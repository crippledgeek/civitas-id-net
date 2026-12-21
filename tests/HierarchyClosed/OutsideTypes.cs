using Civitas.Id.Sweden.Core;
using Civitas.Id.Sweden.Fakers;
using Civitas.Id.Sweden.Format;

namespace HierarchyClosed;

// Each type derives through the copy constructor that the compiler gives every record, which is protected, and
// overrides every abstract member that another assembly can. Only the members it cannot reach stand in the way.

internal sealed record OutsideOfficialId(SwedishOfficialId Source) : SwedishOfficialId(Source)
{
    public override string LongFormat() => "";
    public override string ShortFormat() => "";
    public override string Format(PnrFormat format) => "";
}

internal sealed record OutsidePersonId(PhysicalPersonId Source) : PhysicalPersonId(Source)
{
    // Out of reach, so this line is an error too. It would compile if the member became protected again.
    protected override char GenderDigit => '0';
}

internal sealed record OutsideGeneratedId(GeneratedId Source) : GeneratedId(Source)
{
    public override string Text => "";
}
