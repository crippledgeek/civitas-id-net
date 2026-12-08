using Civitas.Id.Sweden.Format;

namespace Civitas.Id.Sweden.Internal;

/// <summary>How a number is to be written, and the date it is written on, which only an inferred separator resolves.</summary>
/// <param name="Format">The form to write.</param>
/// <param name="Reference">The date the number is written on.</param>
internal readonly record struct FormatRequest(PnrFormat Format, ReferenceDate Reference);
